
using System.Data;
using System.Text.RegularExpressions;
using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.KnowledgeGraph;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiLearningPlatform.Services.Implementations;

public sealed class KnowledgeGraphRelationEnrichmentService
    : IKnowledgeGraphRelationEnrichmentService
{
    private const int MaxNewRelations = 15;

    private readonly ApplicationDbContext _db;
    private readonly IRepository<CourseKnowledgeGraph> _graphs;
    private readonly IRepository<KnowledgeConcept> _concepts;
    private readonly IRepository<KnowledgeConceptEvidence> _evidences;
    private readonly IRepository<KnowledgeRelation> _relations;
    private readonly IRepository<KnowledgeTopic> _topics;
    private readonly IRepository<KnowledgeTopicConcept> _topicConcepts;
    private readonly IRepository<CourseMaterial> _materials;

    private readonly ICourseAccessService _courseAccess;
    private readonly ICourseMaterialContentExtractor _extractor;
    private readonly IKnowledgeGraphCrossChunkRelationService _discovery;
    private readonly IKnowledgeGraphCrossChunkRelationValidator _validator;
    private readonly AiOptions _options;

    private readonly ILogger<KnowledgeGraphRelationEnrichmentService>
        _logger;

    public KnowledgeGraphRelationEnrichmentService(
        ApplicationDbContext db,
        IRepository<CourseKnowledgeGraph> graphs,
        IRepository<KnowledgeConcept> concepts,
        IRepository<KnowledgeConceptEvidence> evidences,
        IRepository<KnowledgeRelation> relations,
        IRepository<KnowledgeTopic> topics,
        IRepository<KnowledgeTopicConcept> topicConcepts,
        IRepository<CourseMaterial> materials,
        ICourseAccessService courseAccess,
        ICourseMaterialContentExtractor extractor,
        IKnowledgeGraphCrossChunkRelationService discovery,
        IKnowledgeGraphCrossChunkRelationValidator validator,
        IOptions<AiOptions> options,
        ILogger<KnowledgeGraphRelationEnrichmentService> logger)
    {
        _db = db;
        _graphs = graphs;
        _concepts = concepts;
        _evidences = evidences;
        _relations = relations;
        _topics = topics;
        _topicConcepts = topicConcepts;
        _materials = materials;
        _courseAccess = courseAccess;
        _extractor = extractor;
        _discovery = discovery;
        _validator = validator;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<KnowledgeRelationEnrichmentResultDto> EnrichAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        await _courseAccess.GetOwnedAsync(courseId);

        var graph = await _graphs.Query()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.CourseId == courseId,
                cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Граф знань курсу не знайдено.");
        }

        var concepts = await _concepts.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .ToListAsync(cancellationToken);

        var conceptIds = concepts
            .Select(x => x.Id)
            .ToHashSet();

        var conceptByKey = concepts.ToDictionary(
            x => x.NormalizedName,
            StringComparer.Ordinal);

        var relationRows = await _relations.Query()
            .AsNoTracking()
            .Where(x =>
                x.SourceConcept.CourseKnowledgeGraphId == graph.Id &&
                x.TargetConcept.CourseKnowledgeGraphId == graph.Id &&
                x.SourceConcept.IsActive &&
                x.TargetConcept.IsActive)
            .Select(x => new
            {
                x.SourceConceptId,
                x.TargetConceptId,
                x.Type
            })
            .ToListAsync(cancellationToken);

        var connectedIds = relationRows
            .SelectMany(x => new[]
            {
                x.SourceConceptId,
                x.TargetConceptId
            })
            .ToHashSet();

        var isolatedIds = conceptIds
            .Where(x => !connectedIds.Contains(x))
            .ToHashSet();

        var topics = await _topics.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .OrderBy(x => x.Order)
            .ToListAsync(cancellationToken);

        if (topics.Count == 0)
        {
            throw new InvalidOperationException(
                "Спочатку згенеруй або актуалізуй " +
                "навчальні теми для поточної ревізії графа.");
        }

        var topicIds = topics.Select(x => x.Id).ToArray();

        var links = await _topicConcepts.Query()
            .AsNoTracking()
            .Where(x =>
                topicIds.Contains(x.KnowledgeTopicId) &&
                x.Concept.CourseKnowledgeGraphId == graph.Id &&
                x.Concept.IsActive)
            .Select(x => new
            {
                x.KnowledgeTopicId,
                x.KnowledgeConceptId
            })
            .ToListAsync(cancellationToken);

        if (!links.Select(x => x.KnowledgeConceptId)
                .ToHashSet().SetEquals(conceptIds))
        {
            throw new InvalidOperationException(
                "Тематична структура не покриває " +
                "всі активні поняття графа.");
        }

        var linkSnapshot = links
            .Select(x => (x.KnowledgeTopicId, x.KnowledgeConceptId))
            .ToHashSet();

        var evidenceRows = await _evidences.Query()
            .AsNoTracking()
            .Where(x =>
                conceptIds.Contains(x.KnowledgeConceptId))
            .Select(x => new
            {
                x.KnowledgeConceptId,
                x.CourseMaterialId,
                x.ChunkIndex,
                x.Excerpt
            })
            .ToListAsync(cancellationToken);

        var evidenceLookup = evidenceRows
            .ToLookup(x => x.KnowledgeConceptId);

        var materialIds = evidenceRows
            .Select(x => x.CourseMaterialId)
            .Distinct()
            .ToArray();

        var materials = await _materials.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseId == courseId &&
                materialIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        if (materials.Count != materialIds.Length)
        {
            throw new InvalidOperationException(
                "Деякі джерела понять більше " +
                "не належать цьому курсу.");
        }

        // Повні тексти фрагментів для перевірки.
        var sourceChunks = new List<CrossChunkSourceDto>();

        foreach (var material in materials)
        {
            var extracted = await _extractor.ExtractAsync(
                material,
                cancellationToken);

            sourceChunks.AddRange(
                extracted.Chunks.Select(x =>
                    new CrossChunkSourceDto(
                        material.Id,
                        x.Index,
                        x.Text)));
        }

        var chunkLookup = sourceChunks.ToDictionary(
            x => (x.MaterialId, x.ChunkIndex),
            x => x.Text);

        var modelKey = _options.DefaultModel;

        if (string.IsNullOrWhiteSpace(modelKey) ||
            !_options.Models.ContainsKey(modelKey))
        {
            throw new InvalidOperationException(
                "AI-модель для пошуку відношень не налаштована.");
        }

        var currentEdges = relationRows
            .Select(x => new Edge(
                x.SourceConceptId,
                x.TargetConceptId,
                x.Type))
            .ToList();

        var existingPairs = currentEdges
            .Select(x => Pair(x.SourceId, x.TargetId))
            .ToHashSet();

        var accepted = new List<AcceptedRelation>();

        // Шукаємо додаткові зв'язки в межах
        // кожної актуальної навчальної теми.
        foreach (var topic in topics)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (accepted.Count >= MaxNewRelations)
                break;

            var members = links
                .Where(x => x.KnowledgeTopicId == topic.Id)
                .Select(x => x.KnowledgeConceptId)
                .ToHashSet();

            if (members.Count < 2 ||
                !members.Overlaps(isolatedIds))
            {
                continue;
            }

            var topicConcepts = concepts
                .Where(x => members.Contains(x.Id))
                .Select(x => new CrossChunkConceptDto(
                    x.NormalizedName,
                    x.Name,
                    x.Description ?? string.Empty,
                    evidenceLookup[x.Id]
                        .Select(e => new CrossChunkEvidenceDto(
                            e.CourseMaterialId,
                            e.ChunkIndex,
                            e.Excerpt))
                        .ToArray()))
                .ToArray();

            var existingTopicRelations = currentEdges
                .Where(x =>
                    members.Contains(x.SourceId) &&
                    members.Contains(x.TargetId))
                .Select(x =>
                {
                    var source = concepts.Single(c =>
                        c.Id == x.SourceId);

                    var target = concepts.Single(c =>
                        c.Id == x.TargetId);

                    return new CrossChunkExistingRelationDto(
                        source.NormalizedName,
                        target.NormalizedName,
                        x.Type);
                })
                .ToArray();

            var proposals = await _discovery.SuggestAsync(
                 topicConcepts,
                 existingTopicRelations,
                 modelKey,
                 cancellationToken,
                 allowSameChunk: true);

            if (proposals.Count == 0)
                continue;

            var validated = await _validator.ValidateAsync(
                proposals,
                topicConcepts,
                sourceChunks,
                modelKey,
                cancellationToken);

            _logger.LogInformation(
                "TOPIC RELATION ENRICHMENT: " +
                "Topic={Topic}, Concepts={Concepts}, " +
                "Proposals={Proposals}, Validated={Validated}",
                topic.Name,
                topicConcepts.Length,
                proposals.Count,
                validated.Count);

            foreach (var proposal in validated)
            {
                if (accepted.Count >= MaxNewRelations)
                    break;

                if (!conceptByKey.TryGetValue(
                        proposal.SourceKey, out var source) ||
                    !conceptByKey.TryGetValue(
                        proposal.TargetKey, out var target))
                {
                    continue;
                }

                if (!members.Contains(source.Id) ||
                    !members.Contains(target.Id) ||
                    source.Id == target.Id)
                {
                    continue;
                }

                if (!isolatedIds.Contains(source.Id) &&
                    !isolatedIds.Contains(target.Id))
                {
                    continue;
                }

                var pair = Pair(source.Id, target.Id);

                if (existingPairs.Contains(pair))
                    continue;

                if (!ValidQuote(
                        proposal.SourceEvidence.MaterialId,
                        proposal.SourceEvidence.ChunkIndex,
                        proposal.SourceEvidence.Excerpt,
                        chunkLookup) ||
                    !ValidQuote(
                        proposal.TargetEvidence.MaterialId,
                        proposal.TargetEvidence.ChunkIndex,
                        proposal.TargetEvidence.Excerpt,
                        chunkLookup))
                {
                    continue;
                }

                if (WouldCreateCycle(
                    source.Id,
                    target.Id,
                    proposal.Type,
                    currentEdges))
                {
                    continue;
                }

                accepted.Add(new AcceptedRelation(
                    source.Id,
                    target.Id,
                    proposal));

                existingPairs.Add(pair);

                currentEdges.Add(new Edge(
                    source.Id,
                    target.Id,
                    proposal.Type));
            }
        }

        if (accepted.Count == 0)
        {
            return new KnowledgeRelationEnrichmentResultDto(
                graph.Id,
                courseId,
                graph.Revision,
                relationRows.Count,
                0,
                relationRows.Count,
                isolatedIds.Count,
                isolatedIds.Count);
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var currentGraph = await _graphs.Query()
            .SingleAsync(
                x => x.Id == graph.Id,
                cancellationToken);

        if (currentGraph.Revision != graph.Revision)
        {
            throw new InvalidOperationException(
                "Граф змінився під час пошуку зв'язків. " +
                "Повтори операцію.");
        }

        var currentTopics = await _topics.Query()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .ToListAsync(cancellationToken);

        if (!currentTopics.Select(x => x.Id)
                .ToHashSet().SetEquals(topicIds))
        {
            throw new InvalidOperationException(
                "Список тем змінився під час пошуку.");
        }

        var currentLinks = await _topicConcepts.Query()
            .AsNoTracking()
            .Where(x =>
                topicIds.Contains(x.KnowledgeTopicId))
            .Select(x => new
            {
                x.KnowledgeTopicId,
                x.KnowledgeConceptId
            })
            .ToListAsync(cancellationToken);

        if (!currentLinks
                .Select(x => (
                    x.KnowledgeTopicId,
                    x.KnowledgeConceptId))
                .ToHashSet()
                .SetEquals(linkSnapshot))
        {
            throw new InvalidOperationException(
                "Склад навчальних тем змінився " +
                "під час пошуку зв'язків.");
        }

        foreach (var item in accepted)
        {
            var proposal = item.Proposal;

            var relation = new KnowledgeRelation
            {
                SourceConceptId = item.SourceId,
                TargetConceptId = item.TargetId,
                Type = proposal.Type
            };

            relation.Evidences.Add(
                new KnowledgeRelationEvidence
                {
                    CourseMaterialId =
                        proposal.SourceEvidence.MaterialId,
                    ChunkIndex =
                        proposal.SourceEvidence.ChunkIndex,
                    Excerpt =
                        proposal.SourceEvidence.Excerpt,
                    Role =
                        KnowledgeRelationEvidenceRole.SourceContext
                });

            relation.Evidences.Add(
                new KnowledgeRelationEvidence
                {
                    CourseMaterialId =
                        proposal.TargetEvidence.MaterialId,
                    ChunkIndex =
                        proposal.TargetEvidence.ChunkIndex,
                    Excerpt =
                        proposal.TargetEvidence.Excerpt,
                    Role =
                        KnowledgeRelationEvidenceRole.TargetContext
                });

            _relations.Create(relation);
        }

        // Семантичний граф змінився,
        // тому збільшуємо його ревізію.
        currentGraph.Revision++;
        currentGraph.UpdatedAtUtc = DateTime.UtcNow;

        // Склад понять у темах не змінювався.
        // Підтверджуємо їхню актуальність
        // для нової ревізії графа.
        foreach (var topic in currentTopics)
        {
            topic.LastSeenRevision = currentGraph.Revision;
        }

        await _relations.SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var connectedAfter = currentEdges
            .SelectMany(x => new[]
            {
                x.SourceId,
                x.TargetId
            })
            .ToHashSet();

        var isolatedAfter = conceptIds.Count(
            id => !connectedAfter.Contains(id));

        _logger.LogInformation(
            "GRAPH RELATION ENRICHMENT COMPLETED: " +
            "CourseId={CourseId}, Added={Added}, " +
            "IsolatedBefore={Before}, IsolatedAfter={After}",
            courseId,
            accepted.Count,
            isolatedIds.Count,
            isolatedAfter);

        return new KnowledgeRelationEnrichmentResultDto(
            graph.Id,
            courseId,
            currentGraph.Revision,
            relationRows.Count,
            accepted.Count,
            relationRows.Count + accepted.Count,
            isolatedIds.Count,
            isolatedAfter);
    }

    private static (int, int) Pair(int a, int b)
    {
        return a < b ? (a, b) : (b, a);
    }

    private static bool ValidQuote(
        int materialId,
        int chunkIndex,
        string excerpt,
        Dictionary<(int, int), string> chunks)
    {
        if (string.IsNullOrWhiteSpace(excerpt) ||
            excerpt.Length > 500 ||
            !chunks.TryGetValue(
                (materialId, chunkIndex),
                out var text))
        {
            return false;
        }

        static string Normalize(string value) =>
            Regex.Replace(value.Trim(), @"\s+", " ");

        return Normalize(text).Contains(
            Normalize(excerpt),
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool WouldCreateCycle(
        int sourceId,
        int targetId,
        KnowledgeRelationType type,
        IReadOnlyList<Edge> edges)
    {
        if (type == KnowledgeRelationType.RelatedTo)
            return false;

        var visited = new HashSet<int>();
        var stack = new Stack<int>();

        stack.Push(targetId);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            if (current == sourceId)
                return true;

            if (!visited.Add(current))
                continue;

            foreach (var edge in edges)
            {
                if (edge.Type == type &&
                    edge.SourceId == current)
                {
                    stack.Push(edge.TargetId);
                }
            }
        }

        return false;
    }

    private sealed record Edge(
        int SourceId,
        int TargetId,
        KnowledgeRelationType Type);

    private sealed record AcceptedRelation(
        int SourceId,
        int TargetId,
        CrossChunkRelationProposalDto Proposal);
}

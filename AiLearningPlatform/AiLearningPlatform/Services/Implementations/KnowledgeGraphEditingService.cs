
using System.Text.RegularExpressions;
using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.KnowledgeGraph;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class KnowledgeGraphEditingService
    : IKnowledgeGraphEditingService
{
    private readonly ApplicationDbContext _db;
    private readonly ICourseAccessService _courseAccess;

    public KnowledgeGraphEditingService(
        ApplicationDbContext db,
        ICourseAccessService courseAccess)
    {
        _db = db;
        _courseAccess = courseAccess;
    }

    public async Task<int> CreateConceptAsync(
        int courseId,
        CreateKnowledgeConceptDto request,
        CancellationToken cancellationToken = default)
    {
        var graph = await GetGraphAsync(courseId, cancellationToken);

        var name = ValidateName(request.Name);
        var description = ValidateDescription(request.Description);
        var normalized = NormalizeName(name);

        var existingConcept = await _db.Set<KnowledgeConcept>()
          .SingleOrDefaultAsync(x =>
              x.CourseKnowledgeGraphId == graph.Id &&
              x.NormalizedName == normalized,
              cancellationToken);

        if (existingConcept?.IsActive == true)
        {
            throw new InvalidOperationException(
                "Поняття з такою назвою вже існує.");
        }

        var topicIds = (request.TopicIds ?? Array.Empty<int>())
            .Distinct()
            .ToArray();

        var activeTopicIds = await _db.Set<KnowledgeTopic>()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        if (activeTopicIds.Length > 0 && topicIds.Length == 0)
        {
            throw new InvalidOperationException(
                "Вибери хоча б одну тему для нового поняття.");
        }

        if (topicIds.Except(activeTopicIds).Any())
        {
            throw new InvalidOperationException(
                "Одна або декілька тем не належать графу.");
        }


        KnowledgeConcept concept;

        if (existingConcept != null)
        {
            // Відновлюємо раніше видалене поняття.
            concept = existingConcept;

            concept.Name = name;
            concept.NormalizedName = normalized;
            concept.Description = description;
            concept.IsActive = true;
            concept.IsManuallyEdited = true;

            // Попередні докази могли втратити актуальність.
            // Нове ручне створення не підтверджує їх повторно.
            var oldEvidences = await _db
                .Set<KnowledgeConceptEvidence>()
                .Where(x => x.KnowledgeConceptId == concept.Id)
                .ToListAsync(cancellationToken);

            _db.Set<KnowledgeConceptEvidence>()
                .RemoveRange(oldEvidences);
        }
        else
        {
            concept = new KnowledgeConcept
            {
                CourseKnowledgeGraphId = graph.Id,
                Name = name,
                NormalizedName = normalized,
                Description = description,
                IsActive = true,
                IsManuallyEdited = true
            };

            _db.Set<KnowledgeConcept>().Add(concept);
        }

        foreach (var topicId in topicIds)
        {
            _db.Set<KnowledgeTopicConcept>().Add(
                new KnowledgeTopicConcept
                {
                    KnowledgeTopicId = topicId,
                    Concept = concept
                });
        }

        await AdvanceRevisionAsync(graph, cancellationToken);

        concept.LastSeenRevision = graph.Revision;

        await _db.SaveChangesAsync(cancellationToken);

        return concept.Id;

    }

    public async Task UpdateConceptAsync(
        int courseId,
        int conceptId,
        UpdateKnowledgeConceptDto request,
        CancellationToken cancellationToken = default)
    {
        var graph = await GetGraphAsync(courseId, cancellationToken);

        var concept = await _db.Set<KnowledgeConcept>()
            .SingleOrDefaultAsync(x =>
                x.Id == conceptId &&
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive,
                cancellationToken);

        if (concept == null)
            throw new KeyNotFoundException("Поняття не знайдено.");

        var name = ValidateName(request.Name);
        var description = ValidateDescription(request.Description);
        var normalized = NormalizeName(name);

        await EnsureUniqueNameAsync(
            graph.Id, normalized, concept.Id, cancellationToken);

        concept.Name = name;
        concept.NormalizedName = normalized;
        concept.Description = description;
        concept.IsManuallyEdited = true;

        await AdvanceRevisionAsync(graph, cancellationToken);

        concept.LastSeenRevision = graph.Revision;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteConceptAsync(
        int courseId,
        int conceptId,
        CancellationToken cancellationToken = default)
    {
        var graph = await GetGraphAsync(courseId, cancellationToken);

        var concept = await _db.Set<KnowledgeConcept>()
            .SingleOrDefaultAsync(x =>
                x.Id == conceptId &&
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive,
                cancellationToken);

        if (concept == null)
            throw new KeyNotFoundException("Поняття не знайдено.");

        concept.IsActive = false;
        concept.IsManuallyEdited = true;

        var relations = await _db.Set<KnowledgeRelation>()
            .Where(x =>
                x.SourceConceptId == conceptId ||
                x.TargetConceptId == conceptId)
            .ToListAsync(cancellationToken);

        _db.Set<KnowledgeRelation>().RemoveRange(relations);

        var topicLinks = await _db.Set<KnowledgeTopicConcept>()
            .Where(x => x.KnowledgeConceptId == conceptId)
            .ToListAsync(cancellationToken);

        _db.Set<KnowledgeTopicConcept>().RemoveRange(topicLinks);

        await AdvanceRevisionAsync(graph, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CreateRelationAsync(
        int courseId,
        CreateKnowledgeRelationDto request,
        CancellationToken cancellationToken = default)
    {
        var graph = await GetGraphAsync(courseId, cancellationToken);

        await ValidateRelationAsync(
            graph.Id,
            request.SourceConceptId,
            request.TargetConceptId,
            request.Type,
            null,
            cancellationToken);

        var relation = new KnowledgeRelation
        {
            SourceConceptId = request.SourceConceptId,
            TargetConceptId = request.TargetConceptId,
            Type = request.Type,
            IsManuallyEdited = true
        };

        _db.Set<KnowledgeRelation>().Add(relation);

        await AdvanceRevisionAsync(graph, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return relation.Id;
    }

    public async Task UpdateRelationAsync(
        int courseId,
        int relationId,
        UpdateKnowledgeRelationDto request,
        CancellationToken cancellationToken = default)
    {
        var graph = await GetGraphAsync(courseId, cancellationToken);

        var relation = await _db.Set<KnowledgeRelation>()
            .SingleOrDefaultAsync(x =>
                x.Id == relationId &&
                x.SourceConcept.CourseKnowledgeGraphId == graph.Id &&
                x.TargetConcept.CourseKnowledgeGraphId == graph.Id,
                cancellationToken);

        if (relation == null)
            throw new KeyNotFoundException("Зв'язок не знайдено.");

        await ValidateRelationAsync(
            graph.Id,
            request.SourceConceptId,
            request.TargetConceptId,
            request.Type,
            relation.Id,
            cancellationToken);

        var changed =
            relation.SourceConceptId != request.SourceConceptId ||
            relation.TargetConceptId != request.TargetConceptId ||
            relation.Type != request.Type;

        if (changed)
        {
            var evidences = await _db
                .Set<KnowledgeRelationEvidence>()
                .Where(x => x.KnowledgeRelationId == relation.Id)
                .ToListAsync(cancellationToken);

            _db.Set<KnowledgeRelationEvidence>()
                .RemoveRange(evidences);

            relation.SourceMaterialId = null;
            relation.SourceChunkIndex = null;
            relation.EvidenceExcerpt = null;
        }

        relation.SourceConceptId = request.SourceConceptId;
        relation.TargetConceptId = request.TargetConceptId;
        relation.Type = request.Type;
        relation.IsManuallyEdited = true;

        await AdvanceRevisionAsync(graph, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteRelationAsync(
        int courseId,
        int relationId,
        CancellationToken cancellationToken = default)
    {
        var graph = await GetGraphAsync(courseId, cancellationToken);

        var relation = await _db.Set<KnowledgeRelation>()
            .SingleOrDefaultAsync(x =>
                x.Id == relationId &&
                x.SourceConcept.CourseKnowledgeGraphId == graph.Id &&
                x.TargetConcept.CourseKnowledgeGraphId == graph.Id,
                cancellationToken);

        if (relation == null)
            throw new KeyNotFoundException("Зв'язок не знайдено.");

        _db.Set<KnowledgeRelation>().Remove(relation);

        await AdvanceRevisionAsync(graph, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<CourseKnowledgeGraph> GetGraphAsync(
        int courseId,
        CancellationToken cancellationToken)
    {
        await _courseAccess.GetOwnedAsync(courseId);

        return await _db.Set<CourseKnowledgeGraph>()
            .SingleOrDefaultAsync(
                x => x.CourseId == courseId,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "Граф знань курсу не знайдено.");
    }

    private async Task AdvanceRevisionAsync(
        CourseKnowledgeGraph graph,
        CancellationToken cancellationToken)
    {
        graph.Revision++;
        graph.UpdatedAtUtc = DateTime.UtcNow;

        var topics = await _db.Set<KnowledgeTopic>()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var topic in topics)
        {
            topic.LastSeenRevision = graph.Revision;
        }
    }

    private async Task EnsureUniqueNameAsync(
        int graphId,
        string normalizedName,
        int? exceptId,
        CancellationToken cancellationToken)
    {
        var exists = await _db.Set<KnowledgeConcept>()
            .AnyAsync(x =>
                x.CourseKnowledgeGraphId == graphId &&
                x.NormalizedName == normalizedName &&
                (!exceptId.HasValue || x.Id != exceptId.Value),
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "Поняття з такою назвою вже існує.");
        }
    }

    private async Task ValidateRelationAsync(
        int graphId,
        int sourceId,
        int targetId,
        KnowledgeRelationType type,
        int? exceptRelationId,
        CancellationToken cancellationToken)
    {
        if (sourceId == targetId)
            throw new InvalidOperationException(
                "Поняття не може мати зв'язок із самим собою.");

        if (!Enum.IsDefined(type))
            throw new InvalidOperationException(
                "Невідомий тип семантичного зв'язку.");

        var ids = new[] { sourceId, targetId };

        var count = await _db.Set<KnowledgeConcept>()
            .CountAsync(x =>
                x.CourseKnowledgeGraphId == graphId &&
                x.IsActive &&
                ids.Contains(x.Id),
                cancellationToken);

        if (count != 2)
            throw new InvalidOperationException(
                "Обидва поняття повинні належати активному графу.");

        var duplicate = await _db.Set<KnowledgeRelation>()
            .AnyAsync(x =>
                (!exceptRelationId.HasValue ||
                 x.Id != exceptRelationId.Value) &&
                ((x.SourceConceptId == sourceId &&
                  x.TargetConceptId == targetId) ||
                 (x.SourceConceptId == targetId &&
                  x.TargetConceptId == sourceId)),
                cancellationToken);

        if (duplicate)
            throw new InvalidOperationException(
                "Між цими поняттями вже існує зв'язок.");

        if (type == KnowledgeRelationType.RelatedTo)
            return;

        var edges = await _db.Set<KnowledgeRelation>()
            .Where(x =>
                x.Type == type &&
                x.SourceConcept.CourseKnowledgeGraphId == graphId &&
                x.TargetConcept.CourseKnowledgeGraphId == graphId &&
                x.SourceConcept.IsActive &&
                x.TargetConcept.IsActive &&
                (!exceptRelationId.HasValue ||
                 x.Id != exceptRelationId.Value))
            .Select(x => new
            {
                x.SourceConceptId,
                x.TargetConceptId
            })
            .ToListAsync(cancellationToken);

        var visited = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(targetId);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            if (current == sourceId)
                throw new InvalidOperationException(
                    "Цей зв'язок створює семантичний цикл.");

            if (!visited.Add(current))
                continue;

            foreach (var edge in edges)
            {
                if (edge.SourceConceptId == current)
                    stack.Push(edge.TargetConceptId);
            }
        }
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException(
                "Назва поняття обов'язкова.");

        var value = Regex.Replace(name.Trim(), @"\s+", " ");

        if (value.Length > 200)
            throw new InvalidOperationException(
                "Назва поняття не може перевищувати 200 символів.");

        return value;
    }

    private static string? ValidateDescription(string? description)
    {
        var value = description?.Trim();

        if (string.IsNullOrEmpty(value))
            return null;

        if (value.Length > 1500)
            throw new InvalidOperationException(
                "Опис не може перевищувати 1500 символів.");

        return value;
    }

    private static string NormalizeName(string name)
    {
        return name.ToUpperInvariant();
    }
}

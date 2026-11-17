
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.KnowledgeGraph;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class KnowledgeGraphService : IKnowledgeGraphService
{
    private readonly IRepository<CourseKnowledgeGraph> _graphRepository;
    private readonly IRepository<KnowledgeConcept> _conceptRepository;
    private readonly IRepository<KnowledgeConceptEvidence> _conceptEvidenceRepository;
    private readonly IRepository<KnowledgeRelation> _relationRepository;
    private readonly IRepository<KnowledgeRelationEvidence> _relationEvidenceRepository;

    private readonly ICourseAccessService _courseAccess;

    public KnowledgeGraphService(
        IRepository<CourseKnowledgeGraph> graphRepository,
        IRepository<KnowledgeConcept> conceptRepository,
        IRepository<KnowledgeConceptEvidence> conceptEvidenceRepository,
        IRepository<KnowledgeRelation> relationRepository,
        IRepository<KnowledgeRelationEvidence> relationEvidenceRepository,
        ICourseAccessService courseAccess)
    {
        _graphRepository = graphRepository;
        _conceptRepository = conceptRepository;
        _conceptEvidenceRepository = conceptEvidenceRepository;
        _relationRepository = relationRepository;
        _relationEvidenceRepository = relationEvidenceRepository;
        _courseAccess = courseAccess;
    }

    public async Task<CourseKnowledgeGraphDto> GetByCourseIdAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        await _courseAccess.GetForReadAsync(courseId);

        // 1. Граф курсу
        var graph = await _graphRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new
            {
                x.Id,
                x.CourseId,
                x.Revision,
                x.CreatedAtUtc,
                x.UpdatedAtUtc
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Для цього курсу граф знань ще не створено.");
        }

        // 2. Актуальні поняття
        var conceptRows = await _conceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.NormalizedName,
                x.Description,
                x.IsManuallyEdited
            })
            .ToListAsync(cancellationToken);

        // 3. Джерела понять
        var conceptEvidenceRows =
            await _conceptEvidenceRepository.Query()
                .AsNoTracking()
                .Where(x =>
                    x.Concept.CourseKnowledgeGraphId == graph.Id &&
                    x.Concept.IsActive)
                .OrderBy(x => x.CourseMaterialId)
                .ThenBy(x => x.ChunkIndex)
                .ThenBy(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    x.KnowledgeConceptId,
                    x.CourseMaterialId,
                    MaterialTitle = x.Material.Title,
                    x.ChunkIndex,
                    x.Excerpt
                })
                .ToListAsync(cancellationToken);

        var conceptEvidenceLookup = conceptEvidenceRows
            .ToLookup(x => x.KnowledgeConceptId);

        var concepts = conceptRows
            .Select(x => new KnowledgeGraphConceptDto(
                x.Id,
                x.Name,
                x.NormalizedName,
                x.Description,
                x.IsManuallyEdited,
                conceptEvidenceLookup[x.Id]
                    .Select(e => new KnowledgeGraphConceptEvidenceDto(
                        e.Id,
                        e.CourseMaterialId,
                        e.MaterialTitle,
                        e.ChunkIndex,
                        e.Excerpt))
                    .ToArray()))
            .ToArray();

        // 4. Актуальні відношення
        var relationRows = await _relationRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.SourceConcept.CourseKnowledgeGraphId == graph.Id &&
                x.TargetConcept.CourseKnowledgeGraphId == graph.Id &&
                x.SourceConcept.IsActive &&
                x.TargetConcept.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.SourceConceptId,
                x.TargetConceptId,
                x.Type,
                x.IsManuallyEdited
            })
            .ToListAsync(cancellationToken);

        // 5. Джерела відношень
        var relationEvidenceRows =
            await _relationEvidenceRepository.Query()
                .AsNoTracking()
                .Where(x =>
                    x.Relation.SourceConcept.CourseKnowledgeGraphId
                        == graph.Id &&
                    x.Relation.TargetConcept.CourseKnowledgeGraphId
                        == graph.Id &&
                    x.Relation.SourceConcept.IsActive &&
                    x.Relation.TargetConcept.IsActive)
                .OrderBy(x => x.KnowledgeRelationId)
                .ThenBy(x => x.Role)
                .ThenBy(x => x.ChunkIndex)
                .Select(x => new
                {
                    x.Id,
                    x.KnowledgeRelationId,
                    x.CourseMaterialId,
                    MaterialTitle = x.Material.Title,
                    x.ChunkIndex,
                    x.Excerpt,
                    x.Role
                })
                .ToListAsync(cancellationToken);

        var relationEvidenceLookup = relationEvidenceRows
            .ToLookup(x => x.KnowledgeRelationId);

        var relations = relationRows
            .Select(x => new KnowledgeGraphRelationDto(
                x.Id,
                x.SourceConceptId,
                x.TargetConceptId,
                x.Type,
                x.IsManuallyEdited,
                relationEvidenceLookup[x.Id]
                    .Select(e => new KnowledgeGraphRelationEvidenceDto(
                        e.Id,
                        e.CourseMaterialId,
                        e.MaterialTitle,
                        e.ChunkIndex,
                        e.Excerpt,
                        e.Role))
                    .ToArray()))
            .ToArray();

        return new CourseKnowledgeGraphDto(
            graph.Id,
            graph.CourseId,
            graph.Revision,
            graph.CreatedAtUtc,
            graph.UpdatedAtUtc,
            concepts,
            relations);
    }

    public async Task DeleteAsync(
        int courseId,
        CancellationToken cancellationToken = default)
    {
        await _courseAccess.GetOwnedAsync(courseId);

        var graph = await _graphRepository.Query()
            .SingleOrDefaultAsync(
                x => x.CourseId == courseId,
                cancellationToken);

        if (graph == null)
        {
            throw new KeyNotFoundException(
                "Граф знань для цього курсу не знайдено.");
        }

        _graphRepository.Delete(graph);

        await _graphRepository.SaveAsync(cancellationToken);
    }
}

using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeGraphEditingService
{
    Task<int> CreateConceptAsync(
        int courseId,
        CreateKnowledgeConceptDto request,
        CancellationToken cancellationToken = default);

    Task UpdateConceptAsync(
        int courseId,
        int conceptId,
        UpdateKnowledgeConceptDto request,
        CancellationToken cancellationToken = default);

    Task DeleteConceptAsync(
        int courseId,
        int conceptId,
        CancellationToken cancellationToken = default);

    Task<int> CreateRelationAsync(
        int courseId,
        CreateKnowledgeRelationDto request,
        CancellationToken cancellationToken = default);

    Task UpdateRelationAsync(
        int courseId,
        int relationId,
        UpdateKnowledgeRelationDto request,
        CancellationToken cancellationToken = default);

    Task DeleteRelationAsync(
        int courseId,
        int relationId,
        CancellationToken cancellationToken = default);
}
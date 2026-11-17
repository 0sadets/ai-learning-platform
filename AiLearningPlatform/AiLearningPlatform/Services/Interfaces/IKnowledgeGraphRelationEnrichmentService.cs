using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeGraphRelationEnrichmentService
{
    Task<KnowledgeRelationEnrichmentResultDto> EnrichAsync(
        int courseId,
        CancellationToken cancellationToken = default);
}

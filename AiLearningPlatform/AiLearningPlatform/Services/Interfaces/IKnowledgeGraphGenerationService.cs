using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeGraphGenerationService
{
    Task<KnowledgeGraphGenerationResultDto> GenerateAsync(
        int courseId,
        GenerateKnowledgeGraphDto request,
        CancellationToken cancellationToken = default);
}

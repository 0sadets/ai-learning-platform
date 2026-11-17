using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeTopicGenerationService
{
    Task<KnowledgeTopicGenerationResultDto> GenerateAsync(
        int courseId,
        bool overwriteManualChanges,
        CancellationToken cancellationToken = default);
}

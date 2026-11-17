using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeGraphSourceStateService
{
    Task<string> CalculateHashAsync(
        int courseId,
        IReadOnlyCollection<int> materialIds,
        CancellationToken cancellationToken = default);

    Task<KnowledgeGraphSourceStatusDto> GetStatusAsync(
        int courseId,
        CancellationToken cancellationToken = default);
}
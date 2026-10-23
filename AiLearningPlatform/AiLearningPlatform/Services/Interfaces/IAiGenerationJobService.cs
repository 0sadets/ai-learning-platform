
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.Ai;

namespace AiLearningPlatform.Services.Interfaces;

public interface IAiGenerationJobService
{
    Task<AiGenerationJob> CreateAsync(
        int courseId,
        AiTestGenerationRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AiGenerationJob?> GetAsync(
        int courseId,
        Guid jobId,
        CancellationToken cancellationToken = default);

    Task<AiGenerationJob?> CancelAsync(
        int courseId,
        Guid jobId,
        CancellationToken cancellationToken = default);
}

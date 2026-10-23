using AiLearningPlatform.Models.DTOs.Ai;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface IAiTestGenerationService
    {
        Task<AiTestGenerationResultDto> GenerateAsync(
            int courseId,
            AiTestGenerationRequestDto request,
            CancellationToken cancellationToken = default);


        Task<AiTestGenerationResultDto> GenerateForJobAsync(
            int courseId,
            AiTestGenerationRequestDto request,
            string? checkpointJson,
            Func<AiGenerationProgressUpdate,
                CancellationToken, Task> saveProgress,
            CancellationToken cancellationToken = default);

    }
}

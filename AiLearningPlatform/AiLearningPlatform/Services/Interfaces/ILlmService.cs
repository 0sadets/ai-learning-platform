
using AiLearningPlatform.Models.DTOs.Ai;

namespace AiLearningPlatform.Services.Interfaces;

public interface ILlmService
{
    Task<LlmGenerationResult> GenerateAsync(
        LlmGenerationRequest request,
        CancellationToken cancellationToken = default);
}

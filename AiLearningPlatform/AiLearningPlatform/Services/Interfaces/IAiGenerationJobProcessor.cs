
using AiLearningPlatform.Models.Domain.Entities;

namespace AiLearningPlatform.Services.Interfaces;

public interface IAiGenerationJobProcessor
{
    Task ProcessAsync(
        AiGenerationJob job,
        CancellationToken cancellationToken = default);
}

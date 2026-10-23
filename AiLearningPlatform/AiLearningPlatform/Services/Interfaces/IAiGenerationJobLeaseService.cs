
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.Ai;

namespace AiLearningPlatform.Services.Interfaces;

public interface IAiGenerationJobLeaseService
{
    Task<AiGenerationJob?> TryAcquireNextAsync(
        CancellationToken cancellationToken = default);

    Task<bool> RenewLeaseAsync(
        Guid jobId,
        Guid leaseToken,
        CancellationToken cancellationToken = default);

    Task<bool> SaveProgressAsync(
        Guid jobId,
        Guid leaseToken,
        AiGenerationProgressUpdate progress,
        CancellationToken cancellationToken = default);

    Task<bool> CompleteAsync(
        Guid jobId,
        Guid leaseToken,
        CancellationToken cancellationToken = default);

    Task<bool> FailAsync(
        Guid jobId,
        Guid leaseToken,
        string error,
        CancellationToken cancellationToken = default);

    Task<bool> AcknowledgeCancellationAsync(
        Guid jobId,
        Guid leaseToken,
        CancellationToken cancellationToken = default);
}

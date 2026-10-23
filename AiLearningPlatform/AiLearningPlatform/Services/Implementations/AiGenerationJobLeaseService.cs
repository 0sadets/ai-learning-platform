
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class AiGenerationJobLeaseService<TDbContext>
    : IAiGenerationJobLeaseService
    where TDbContext : DbContext
{
    private static readonly TimeSpan LeaseDuration =
        TimeSpan.FromMinutes(3);

    private const int MaxStaleRecoveries = 3;

    private readonly TDbContext _db;
    private readonly ILogger<AiGenerationJobLeaseService<TDbContext>> _logger;

    public AiGenerationJobLeaseService(
        TDbContext db,
        ILogger<AiGenerationJobLeaseService<TDbContext>> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<AiGenerationJob?> TryAcquireNextAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var jobs = _db.Set<AiGenerationJob>();

        // Завершуємо скасовані завдання,
        // у яких попередній worker перестав працювати.
        await jobs
            .Where(x =>
                x.Status == AiGenerationJobStatus.Processing &&
                x.CancellationRequestedAtUtc != null &&
                x.LeaseExpiresAtUtc != null &&
                x.LeaseExpiresAtUtc <= now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        AiGenerationJobStatus.Cancelled)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now)
                    .SetProperty(
                        x => x.LeaseToken,
                        (Guid?)null)
                    .SetProperty(
                        x => x.LeaseExpiresAtUtc,
                        (DateTime?)null),
                cancellationToken);

        // Якщо тричі відновлювали прострочене
        // завдання — завершуємо його помилкою.
        await jobs
            .Where(x =>
                x.Status == AiGenerationJobStatus.Processing &&
                x.CancellationRequestedAtUtc == null &&
                x.LeaseExpiresAtUtc != null &&
                x.LeaseExpiresAtUtc <= now &&
                x.RetryCount >= MaxStaleRecoveries)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        AiGenerationJobStatus.Failed)
                    .SetProperty(
                        x => x.ErrorMessage,
                        "Перевищено кількість спроб " +
                        "відновлення фонового завдання.")
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now)
                    .SetProperty(
                        x => x.LeaseToken,
                        (Guid?)null)
                    .SetProperty(
                        x => x.LeaseExpiresAtUtc,
                        (DateTime?)null),
                cancellationToken);

        var token = Guid.NewGuid();
        var expiresAt = now.Add(LeaseDuration);

        var pending = (int)AiGenerationJobStatus.Pending;
        var processing = (int)AiGenerationJobStatus.Processing;

        // ОДИН атомарний SQL-запит PostgreSQL.
        // Два worker-и не отримають одну й ту саму
        // заблоковану строку черги.
        var affected = await _db.Database
            .ExecuteSqlInterpolatedAsync($"""
                WITH candidate AS
                (
                    SELECT "Id"
                    FROM "AiGenerationJobs"
                    WHERE "CancellationRequestedAtUtc" IS NULL
                      AND
                      (
                          "Status" = {pending}
                          OR
                          (
                              "Status" = {processing}
                              AND "LeaseExpiresAtUtc" IS NOT NULL
                              AND "LeaseExpiresAtUtc" <= {now}
                              AND "RetryCount" < {MaxStaleRecoveries}
                          )
                      )
                    ORDER BY "CreatedAtUtc", "Id"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED
                )
                UPDATE "AiGenerationJobs" AS job
                SET
                    "RetryCount" =
                        CASE
                            WHEN job."Status" = {processing}
                            THEN job."RetryCount" + 1
                            ELSE job."RetryCount"
                        END,
                    "Status" = {processing},
                    "LeaseToken" = {token},
                    "LeaseExpiresAtUtc" = {expiresAt},
                    "LastHeartbeatAtUtc" = {now},
                    "StartedAtUtc" =
                        COALESCE(job."StartedAtUtc", {now}),
                    "UpdatedAtUtc" = {now}
                FROM candidate
                WHERE job."Id" = candidate."Id";
                """, cancellationToken);

        if (affected == 0)
            return null;

        // Отримуємо лише щойно захоплене завдання.
        var acquiredJob = await jobs
            .AsNoTracking()
            .SingleAsync(
                x => x.LeaseToken == token &&
                     x.Status == AiGenerationJobStatus.Processing,
                cancellationToken);

        _logger.LogInformation(
            "AI generation job acquired. " +
            "JobId={JobId}, RetryCount={RetryCount}",
            acquiredJob.Id,
            acquiredJob.RetryCount);

        return acquiredJob;
    }


    public async Task<bool> RenewLeaseAsync(
        Guid jobId,
        Guid leaseToken,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var affected = await _db.Set<AiGenerationJob>()
            .Where(x =>
                x.Id == jobId &&
                x.Status == AiGenerationJobStatus.Processing &&
                x.LeaseToken == leaseToken &&
                x.LeaseExpiresAtUtc > now &&
                x.CancellationRequestedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.LeaseExpiresAtUtc,
                        now.Add(LeaseDuration))
                    .SetProperty(
                        x => x.LastHeartbeatAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now),
                cancellationToken);

        return affected == 1;
    }


    public async Task<bool> SaveProgressAsync(
        Guid jobId,
        Guid leaseToken,
        AiGenerationProgressUpdate progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);

        var now = DateTime.UtcNow;

        var affected = await _db.Set<AiGenerationJob>()
            .Where(x =>
                x.Id == jobId &&
                x.Status == AiGenerationJobStatus.Processing &&
                x.LeaseToken == leaseToken &&
                x.LeaseExpiresAtUtc > now &&

                x.CancellationRequestedAtUtc == null &&

                progress.GeneratedQuestionsCount >=
                    x.GeneratedQuestionsCount &&
                progress.GeneratedQuestionsCount <=
                    x.RequestedQuestionsCount &&
                progress.LlmCallsCount >= x.LlmCallsCount &&
                progress.PromptTokensCount >= x.PromptTokensCount &&
                progress.CompletionTokensCount >= x.CompletionTokensCount)

            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.GeneratedQuestionsCount,
                        progress.GeneratedQuestionsCount)
                    .SetProperty(
                        x => x.CurrentBatchIndex,
                        progress.CurrentBatchIndex)
                    .SetProperty(
                        x => x.TotalBatches,
                        progress.TotalBatches)
                    .SetProperty(
                        x => x.LlmCallsCount,
                        progress.LlmCallsCount)
                    .SetProperty(
                        x => x.PromptTokensCount,
                        progress.PromptTokensCount)
                    .SetProperty(
                        x => x.CompletionTokensCount,
                        progress.CompletionTokensCount)
                    .SetProperty(
                        x => x.ModelId,
                        progress.ModelId)
                    .SetProperty(
                        x => x.CheckpointJson,
                        progress.CheckpointJson)
                    .SetProperty(
                        x => x.ResultJson,
                        progress.ResultJson)
                    .SetProperty(
                        x => x.LastHeartbeatAtUtc,
                        now)
                    .SetProperty(
                        x => x.LeaseExpiresAtUtc,
                        now.Add(LeaseDuration))
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now),
                cancellationToken);

        return affected == 1;
    }

    public async Task<bool> CompleteAsync(
        Guid jobId,
        Guid leaseToken,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var affected = await _db.Set<AiGenerationJob>()
            .Where(x =>
                x.Id == jobId &&
                x.Status == AiGenerationJobStatus.Processing &&
                x.LeaseToken == leaseToken &&
                x.LeaseExpiresAtUtc > now &&
                x.CancellationRequestedAtUtc == null &&
                x.GeneratedQuestionsCount > 0 &&
                x.ResultJson != null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        x => x.GeneratedQuestionsCount ==
                             x.RequestedQuestionsCount
                            ? AiGenerationJobStatus.Completed
                            : AiGenerationJobStatus.PartiallyCompleted)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now)
                    .SetProperty(
                        x => x.LeaseToken,
                        (Guid?)null)
                    .SetProperty(
                        x => x.LeaseExpiresAtUtc,
                        (DateTime?)null),
                cancellationToken);

        return affected == 1;
    }

    public async Task<bool> FailAsync(
        Guid jobId,
        Guid leaseToken,
        string error,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var safeError = string.IsNullOrWhiteSpace(error)
            ? "Не вдалося завершити генерацію."
            : error.Length > 2000
                ? error[..2000]
                : error;

        var affected = await _db.Set<AiGenerationJob>()
            .Where(x =>
                x.Id == jobId &&
                x.Status == AiGenerationJobStatus.Processing &&
                x.LeaseToken == leaseToken &&
                x.LeaseExpiresAtUtc > now &&
                x.CancellationRequestedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        x => x.GeneratedQuestionsCount > 0 &&
                             x.ResultJson != null
                            ? AiGenerationJobStatus.PartiallyCompleted
                            : AiGenerationJobStatus.Failed)
                    .SetProperty(
                        x => x.ErrorMessage,
                        safeError)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now)
                    .SetProperty(
                        x => x.LeaseToken,
                        (Guid?)null)
                    .SetProperty(
                        x => x.LeaseExpiresAtUtc,
                        (DateTime?)null),
                cancellationToken);

        return affected == 1;
    }


    public async Task<bool> AcknowledgeCancellationAsync(
        Guid jobId,
        Guid leaseToken,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var affected = await _db.Set<AiGenerationJob>()
            .Where(x =>
                x.Id == jobId &&
                x.Status == AiGenerationJobStatus.Processing &&
                x.LeaseToken == leaseToken &&
                x.LeaseExpiresAtUtc > now &&
                x.CancellationRequestedAtUtc != null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        AiGenerationJobStatus.Cancelled)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now)
                    .SetProperty(
                        x => x.LeaseToken,
                        (Guid?)null)
                    .SetProperty(
                        x => x.LeaseExpiresAtUtc,
                        (DateTime?)null),
                cancellationToken);

        return affected == 1;
    }

}

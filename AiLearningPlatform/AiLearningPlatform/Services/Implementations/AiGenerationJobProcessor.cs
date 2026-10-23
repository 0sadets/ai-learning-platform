
using System.Text.Json;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class AiGenerationJobProcessor<TDbContext>
    : IAiGenerationJobProcessor
    where TDbContext : DbContext
{
    private readonly TDbContext _db;
    private readonly IAiTestGenerationService _generator;
    private readonly IAiGenerationJobLeaseService _leaseService;
    private readonly ILogger<AiGenerationJobProcessor<TDbContext>>
        _logger;

    public AiGenerationJobProcessor(
        TDbContext db,
        IAiTestGenerationService generator,
        IAiGenerationJobLeaseService leaseService,
        ILogger<AiGenerationJobProcessor<TDbContext>> logger)
    {
        _db = db;
        _generator = generator;
        _leaseService = leaseService;
        _logger = logger;
    }

    public async Task ProcessAsync(
        AiGenerationJob job,
        CancellationToken cancellationToken = default)
    {
        if (job.LeaseToken is not Guid leaseToken)
        {
            throw new InvalidOperationException(
                "AI generation job не має активного lease.");
        }

        // Десеріалізуємо параметри, які були
        // перевірені під час створення job.
        var request = JsonSerializer.Deserialize<
            AiTestGenerationRequestDto>(
                job.RequestJson,
                new JsonSerializerOptions(
                    JsonSerializerDefaults.Web));

        if (request == null)
        {
            throw new InvalidOperationException(
                "Не вдалося прочитати параметри генерації.");
        }

        // Повторно перевіряємо власника курсу.
        // Не використовуємо HTTP-контекст!
        var stillOwner = await _db.Set<Course>()
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == job.CourseId &&
                     x.CreatedByUserId ==
                         job.RequestedByUserId,
                cancellationToken);

        if (!stillOwner)
        {
            throw new InvalidOperationException(
                "Користувач більше не має права " +
                "генерувати питання для цього курсу.");
        }

        _logger.LogInformation(
            "Starting AI generation job {JobId}. " +
            "Requested={Count}, Resume={Resume}",
            job.Id,
            job.RequestedQuestionsCount,
            !string.IsNullOrWhiteSpace(job.CheckpointJson));

        await _generator.GenerateForJobAsync(
            job.CourseId,
            request,
            job.CheckpointJson,
            async (progress, token) =>
            {
                // Усі операції збереження перевіряють
                // актуальний LeaseToken.
                var saved = await _leaseService
                    .SaveProgressAsync(
                        job.Id,
                        leaseToken,
                        progress,
                        token);

                if (!saved)
                {
                    // Lease втрачено, завершено або
                    // користувач запросив скасування.
                    // Не можна продовжувати виклики Gemini.
                    throw new OperationCanceledException(
                        "AI generation job більше " +
                        "не має права запису.",
                        token);
                }
            },
            cancellationToken);

        _logger.LogInformation(
            "AI generation job processing finished. " +
            "JobId={JobId}",
            job.Id);
    }
}

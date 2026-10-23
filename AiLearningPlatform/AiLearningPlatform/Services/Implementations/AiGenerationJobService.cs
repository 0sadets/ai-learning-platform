
using System.Text.Json;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Implementations.Helpers;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class AiGenerationJobService<TDbContext>
    : IAiGenerationJobService
    where TDbContext : DbContext
{
    private const int MaxMaterials = 5;
    private const int MaxJobQuestions = 30;

    private readonly TDbContext _db;
    private readonly ICourseAccessService _courseAccess;
    private readonly ICurrentUserService _currentUser;

    public AiGenerationJobService(
        TDbContext db,
        ICourseAccessService courseAccess,
        ICurrentUserService currentUser)
    {
        _db = db;
        _courseAccess = courseAccess;
        _currentUser = currentUser;
    }

    public async Task<AiGenerationJob> CreateAsync(
        int courseId,
        AiTestGenerationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        // Перевірка власника курсу
        await _courseAccess.GetOwnedAsync(courseId);

        ValidateRequest(request);

        var materialIds = request.MaterialIds
            .Distinct()
            .ToArray();

        // Усі вибрані матеріали повинні
        // належати саме цьому курсу.
        var foundCount = await _db.Set<CourseMaterial>()
            .AsNoTracking()
            .CountAsync(
                x => x.CourseId == courseId &&
                     materialIds.Contains(x.Id),
                cancellationToken);

        if (foundCount != materialIds.Length)
        {
            throw new ArgumentException(
                "Деякі навчальні матеріали " +
                "не належать вибраному курсу.");
        }

        var now = DateTime.UtcNow;

        var job = new AiGenerationJob
        {
            Id = Guid.NewGuid(),

            CourseId = courseId,
            RequestedByUserId = _currentUser.UserId,

            Status = AiGenerationJobStatus.Pending,

            RequestedQuestionsCount =
                request.QuestionsCount,

            GeneratedQuestionsCount = 0,

            CurrentBatchIndex = 0,
            TotalBatches = 0,

            LlmCallsCount = 0,
            PromptTokensCount = 0,
            CompletionTokensCount = 0,

            RequestJson = JsonSerializer.Serialize(
                request,
                new JsonSerializerOptions(
                    JsonSerializerDefaults.Web)),

            RetryCount = 0,

            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.Set<AiGenerationJob>().Add(job);

        await _db.SaveChangesAsync(cancellationToken);

        return job;
    }

    public async Task<AiGenerationJob?> GetAsync(
        int courseId,
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        await _courseAccess.GetOwnedAsync(courseId);

        return await _db.Set<AiGenerationJob>()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == jobId &&
                     x.CourseId == courseId &&
                     x.RequestedByUserId ==
                         _currentUser.UserId,
                cancellationToken);
    }

    public async Task<AiGenerationJob?> CancelAsync(
        int courseId,
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        await _courseAccess.GetOwnedAsync(courseId);

        var jobs = _db.Set<AiGenerationJob>();

        var userId = _currentUser.UserId;
        var now = DateTime.UtcNow;

        // 1. Завдання ще очікує:
        // одразу скасовуємо.
        await jobs
            .Where(x =>
                x.Id == jobId &&
                x.CourseId == courseId &&
                x.RequestedByUserId == userId &&
                x.Status == AiGenerationJobStatus.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        AiGenerationJobStatus.Cancelled)
                    .SetProperty(
                        x => x.CancellationRequestedAtUtc,
                        now)
                    .SetProperty(
                        x => x.CompletedAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now),
                cancellationToken);

        // 2. Завдання виконується:
        // лише сигналізуємо worker-у.
        await jobs
            .Where(x =>
                x.Id == jobId &&
                x.CourseId == courseId &&
                x.RequestedByUserId == userId &&
                x.Status == AiGenerationJobStatus.Processing &&
                x.CancellationRequestedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.CancellationRequestedAtUtc,
                        now)
                    .SetProperty(
                        x => x.UpdatedAtUtc,
                        now),
                cancellationToken);

        // Повертаємо актуальний стан,
        // не використовуючи tracked entity.
        return await jobs
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == jobId &&
                     x.CourseId == courseId &&
                     x.RequestedByUserId == userId,
                cancellationToken);
    }

    private static void ValidateRequest(
        AiTestGenerationRequestDto request)
    {
        if (request == null)
        {
            throw new ArgumentException(
                "Параметри генерації не передано.");
        }

        if (request.MaterialIds == null ||
            request.MaterialIds.Count == 0 ||
            request.MaterialIds.Distinct().Count() >
                MaxMaterials ||
            request.MaterialIds.Any(x => x <= 0))
        {
            throw new ArgumentException(
                "Вибери від 1 до 5 навчальних матеріалів.");
        }

        if (string.IsNullOrWhiteSpace(
                request.Difficulty) ||
            !new[] { "easy", "medium", "hard" }
                .Contains(
                    request.Difficulty,
                    StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Складність: easy, medium або hard.");
        }

        var counts = request.QuestionCounts;

        if (counts == null ||
            counts.SingleChoice < 0 ||
            counts.MultipleChoice < 0 ||
            counts.TrueFalse < 0)
        {
            throw new ArgumentException(
                "Некоректна кількість запитань за типами.");
        }

        AiExistingQuestionsValidator.Validate(
            request.ExistingQuestions);

        var total =
            (long)counts.SingleChoice +
            counts.MultipleChoice +
            counts.TrueFalse;

        if (total < 1 || total > MaxJobQuestions)
        {
            throw new ArgumentException(
                $"Для фонового завдання дозволено " +
                $"від 1 до {MaxJobQuestions} запитань.");
        }

    }
}

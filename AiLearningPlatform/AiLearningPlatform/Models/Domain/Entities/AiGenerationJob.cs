
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class AiGenerationJob
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Кому належить генерація
    public int CourseId { get; set; }
    public int RequestedByUserId { get; set; }

    // Поточний стан
    public AiGenerationJobStatus Status { get; set; }
        = AiGenerationJobStatus.Pending;

    // Прогрес за запитаннями
    public int RequestedQuestionsCount { get; set; }
    public int GeneratedQuestionsCount { get; set; }

    // Прогрес обробки контексту
    public int CurrentBatchIndex { get; set; }
    public int TotalBatches { get; set; }

    // Використання AI
    public int LlmCallsCount { get; set; }
    public long PromptTokensCount { get; set; }
    public long CompletionTokensCount { get; set; }

    public string? ModelId { get; set; }

    // JSON із параметрами запиту:
    // MaterialIds, Difficulty, QuestionCounts
    public string RequestJson { get; set; } = "{}";

    // JSON із планом генерації
    public string? PlanJson { get; set; }

    // Стан для відновлення незавершеного завдання
    public string? CheckpointJson { get; set; }

    // Поточні або фінальні перевірені питання
    public string? ResultJson { get; set; }

    // Повідомлення про помилку
    public string? ErrorMessage { get; set; }

    // Запит на скасування
    public DateTime? CancellationRequestedAtUtc
    { get; set; }

    // Контроль права worker-а виконувати завдання
    public Guid? LeaseToken { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public DateTime? LastHeartbeatAtUtc { get; set; }

    public int RetryCount { get; set; }

    // Часові позначки
    public DateTime CreatedAtUtc { get; set; }
        = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; }
        = DateTime.UtcNow;

    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

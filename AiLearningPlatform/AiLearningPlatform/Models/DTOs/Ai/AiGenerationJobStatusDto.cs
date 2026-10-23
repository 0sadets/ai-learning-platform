
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.Ai;

public sealed class AiGenerationJobStatusDto
{
    public Guid Id { get; set; }
    public int CourseId { get; set; }

    public string Status { get; set; } = string.Empty;

    public int RequestedQuestionsCount { get; set; }
    public int GeneratedQuestionsCount { get; set; }

    public decimal ProgressPercentage { get; set; }

    public int CurrentBatchIndex { get; set; }
    public int TotalBatches { get; set; }

    public int LlmCallsCount { get; set; }

    public string? ModelId { get; set; }
    public string? ErrorMessage { get; set; }

    public bool CancellationRequested { get; set; }
    public bool IsFinished { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public static AiGenerationJobStatusDto FromEntity(
        AiGenerationJob job)
    {
        var progress = job.RequestedQuestionsCount > 0
            ? Math.Round(
                100m * job.GeneratedQuestionsCount /
                job.RequestedQuestionsCount,
                1)
            : 0m;

        var isFinished = job.Status is
            AiGenerationJobStatus.Completed or
            AiGenerationJobStatus.PartiallyCompleted or
            AiGenerationJobStatus.Failed or
            AiGenerationJobStatus.Cancelled;

        return new AiGenerationJobStatusDto
        {
            Id = job.Id,
            CourseId = job.CourseId,

            Status = job.Status.ToString(),

            RequestedQuestionsCount =
                job.RequestedQuestionsCount,

            GeneratedQuestionsCount =
                job.GeneratedQuestionsCount,

            ProgressPercentage = progress,

            CurrentBatchIndex = job.CurrentBatchIndex,
            TotalBatches = job.TotalBatches,

            LlmCallsCount = job.LlmCallsCount,

            ModelId = job.ModelId,
            ErrorMessage = job.ErrorMessage,

            CancellationRequested =
                job.CancellationRequestedAtUtc.HasValue,

            IsFinished = isFinished,

            CreatedAtUtc = job.CreatedAtUtc,
            StartedAtUtc = job.StartedAtUtc,
            CompletedAtUtc = job.CompletedAtUtc
        };
    }
}

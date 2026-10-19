using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.Tests
{
    public class StudentTestProgressDto
    {
        public StudentTestStatus Status { get; set; }

        public int AttemptsCount { get; set; }

        public int CompletedAttemptsCount { get; set; }

        public int? RemainingAttempts { get; set; }

        public int? ActiveAttemptId { get; set; }

        public int? BestScore { get; set; }

        public int? BestMaxScore { get; set; }

        public decimal? BestPercentage { get; set; }

        public DateTime? LastCompletedAt { get; set; }

        public bool IsDeadlinePassed { get; set; }

        public bool CanStartNewAttempt { get; set; }

        public bool CanContinueAttempt { get; set; }
    }
}

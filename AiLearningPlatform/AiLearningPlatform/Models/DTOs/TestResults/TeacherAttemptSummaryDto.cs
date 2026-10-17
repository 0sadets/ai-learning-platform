using AiLearningPlatform.Models.Domain.Entities;

namespace AiLearningPlatform.Models.DTOs.TestResults
{
    public class TeacherAttemptSummaryDto
    {
        public int AttemptId { get; set; }

        public TestAttemptStatus Status { get; set; }

        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public int? Score { get; set; }
        public int? MaxScore { get; set; }
        public decimal? Percentage { get; set; }
    }
}

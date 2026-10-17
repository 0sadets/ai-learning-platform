using AiLearningPlatform.Models.Domain.Entities;

namespace AiLearningPlatform.Models.DTOs.TestAttempts
{
    public class TestAttemptResultDto
    {
        public int Id { get; set; }

        public int TestId { get; set; }

        public TestAttemptStatus Status { get; set; }

        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public int? Score { get; set; }
        public int? MaxScore { get; set; }

        public decimal? Percentage { get; set; }
    }
}
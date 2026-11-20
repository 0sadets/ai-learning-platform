namespace AiLearningPlatform.Models.Domain.Entities
{
    public class TestAttempt
    {
        public int Id { get; set; }

        public int TestId { get; set; }

        public int UserId { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }
        public TestAttemptStatus Status { get; set; } = TestAttemptStatus.InProgress;


        public int? Score { get; set; }
        public int? MaxScore { get; set; }
        public decimal? Percentage { get; set; }
        public bool KnowledgeAssessmentsCaptured { get; set; }

        public Test Test { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;

        public ICollection<StudentAnswer> Answers { get; set; }
            = new List<StudentAnswer>();
    }
    public enum TestAttemptStatus
    {
        InProgress = 1,
        Completed = 2
    }
}

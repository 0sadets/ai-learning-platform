namespace AiLearningPlatform.Models.Domain.Entities
{
    public class StudentAnswer
    {
        public int Id { get; set; }

        public int TestAttemptId { get; set; }

        public int QuestionId { get; set; }

        public string? TextAnswer { get; set; }

        public bool? IsCorrect { get; set; }

        public TestAttempt TestAttempt { get; set; } = null!;

        public Question Question { get; set; } = null!;

        public ICollection<StudentAnswerOption> SelectedOptions { get; set; }
            = new List<StudentAnswerOption>();
    }
}

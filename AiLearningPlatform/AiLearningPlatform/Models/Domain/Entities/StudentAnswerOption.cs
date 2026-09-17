namespace AiLearningPlatform.Models.Domain.Entities
{
    public class StudentAnswerOption
    {
        public int StudentAnswerId { get; set; }

        public int AnswerOptionId { get; set; }

        public StudentAnswer StudentAnswer { get; set; } = null!;

        public AnswerOption AnswerOption { get; set; } = null!;
    }
}

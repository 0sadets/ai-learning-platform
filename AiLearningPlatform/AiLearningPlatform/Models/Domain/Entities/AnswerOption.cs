namespace AiLearningPlatform.Models.Domain.Entities
{
    public class AnswerOption
    {
        public int Id { get; set; }

        public int QuestionId { get; set; }

        public string Text { get; set; } = null!;

        public bool IsCorrect { get; set; }

        public int Order { get; set; }

        public Question Question { get; set; } = null!;
    }
}

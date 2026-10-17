using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities
{
    public class Question
    {
        public int Id { get; set; }

        public int TestId { get; set; }

        public string Text { get; set; } = null!;

        public QuestionType Type { get; set; }
        public int Points { get; set; } = 1;

        public int Order { get; set; }

        public Test Test { get; set; } = null!;
        public ICollection<AnswerOption> AnswerOptions { get; set; }
            = new List<AnswerOption>();

        public ICollection<StudentAnswer> StudentAnswers { get; set; }
            = new List<StudentAnswer>();
    }
}

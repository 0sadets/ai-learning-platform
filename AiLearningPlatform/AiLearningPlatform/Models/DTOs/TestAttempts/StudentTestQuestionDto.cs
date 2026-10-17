using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.TestAttempts
{
    public class StudentTestQuestionDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = null!;

        public QuestionType Type { get; set; }

        public int Order { get; set; }
        public int Points { get; set; }

        public List<StudentTestOptionDto> AnswerOptions
        { get; set; } = new();
    }

    public class StudentTestOptionDto
    {
        public int Id { get; set; }
        public string Text { get; set; } = null!;
        public int Order { get; set; }
    }
}
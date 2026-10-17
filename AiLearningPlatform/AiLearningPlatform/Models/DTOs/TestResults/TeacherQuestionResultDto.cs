using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.TestResults
{
    public class TeacherQuestionResultDto
    {
        public int QuestionId { get; set; }

        public string Text { get; set; } = null!;

        public QuestionType Type { get; set; }

        public int Order { get; set; }

        public int Points { get; set; }
        public int EarnedPoints { get; set; }

        public bool WasAnswered { get; set; }
        public bool IsCorrect { get; set; }

        public List<TeacherAnswerOptionResultDto> AnswerOptions
        { get; set; } = new();
    }
}

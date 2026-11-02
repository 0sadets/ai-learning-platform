using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;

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
        public List<AttemptQuestionResultDto> Questions { get; set; }
         = new();
    }

    public class AttemptQuestionResultDto
    {
        public int QuestionId { get; set; }

        public string Text { get; set; } = null!;

        public QuestionType Type { get; set; }

        public int Points { get; set; }

        public int Order { get; set; }

        public bool IsAnswered { get; set; }

        public bool? IsCorrect { get; set; }

        public string? TextAnswer { get; set; }

        public List<AttemptAnswerOptionDto> AnswerOptions { get; set; }
            = new();

        // AI та джерело
        public bool IsAiGenerated { get; set; }

        public int? SourceMaterialId { get; set; }

        public string? SourceMaterialTitle { get; set; }

        public int? SourceChunkIndex { get; set; }

        public string? SourceExcerpt { get; set; }
    }

    public class AttemptAnswerOptionDto
    {
        public int Id { get; set; }

        public string Text { get; set; } = null!;

        public int Order { get; set; }

        public bool IsCorrect { get; set; }

        public bool IsSelected { get; set; }
    }
}
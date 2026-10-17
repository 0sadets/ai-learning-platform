using AiLearningPlatform.Models.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.TestQuestions
{
    public class AnswerOptionDto
    {
        public int Id { get; set; }

        public string Text { get; set; } = null!;

        public bool IsCorrect { get; set; }

        public int Order { get; set; }
    }
    public class CreateAnswerOptionDto
    {
        [Required]
        [StringLength(1000)]
        public string Text { get; set; } = null!;

        public bool IsCorrect { get; set; }
    }
    public class CreateQuestionDto
    {
        [Required]
        [StringLength(2000)]
        public string Text { get; set; } = null!;

        public QuestionType Type { get; set; }

        [Range(1, int.MaxValue)]
        public int Points { get; set; } = 1;

        [Required]
        [MinLength(2)]
        public List<CreateAnswerOptionDto> AnswerOptions
        { get; set; } = new();
    }
}

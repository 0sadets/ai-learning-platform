using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.TestQuestions
{
    public class UpdateQuestionDto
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
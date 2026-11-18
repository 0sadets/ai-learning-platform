using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.TestQuestions
{
    public class UpdateQuestionDto
    {
        [Required(ErrorMessage = "Введіть текст питання.")]
        [StringLength(
           2000,
           ErrorMessage = "Текст питання не може перевищувати 2000 символів."
       )]
        public string Text { get; set; } = null!;

        public QuestionType Type { get; set; }

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "Кількість балів повинна бути більшою за нуль."
        )]
        public int Points { get; set; } = 1;

        [Required]
        [MinLength(2)]
        public List<CreateAnswerOptionDto> AnswerOptions
        { get; set; } = new();

        public List<int>? KnowledgeConceptIds { get; set; }
    }
}
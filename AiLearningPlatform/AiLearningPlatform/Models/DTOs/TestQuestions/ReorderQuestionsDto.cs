using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.TestQuestions
{
    public class ReorderQuestionsDto
    {
        [Required]
        [MinLength(1)]
        public List<int> QuestionIds { get; set; } = new();
    }
}

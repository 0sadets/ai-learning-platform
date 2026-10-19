using AiLearningPlatform.Models.DTOs.TestQuestions;
using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.Tests
{
    public class SaveFullTestDto
    {
        [Required]
        [StringLength(200, MinimumLength = 3)]
        public string Title { get; set; } = null!;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Range(1, int.MaxValue)]
        public int? MaxAttempts { get; set; }

        public DateTime? Deadline { get; set; }

        [Required]
        public List<CreateQuestionDto> Questions
        { get; set; } = new();
    }
}

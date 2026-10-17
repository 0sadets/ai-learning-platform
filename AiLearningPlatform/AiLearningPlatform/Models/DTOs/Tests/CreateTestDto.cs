using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.Tests
{
    public class CreateTestDto
    {
        [Required]
        [StringLength(200, MinimumLength = 3)]
        public string Title { get; set; } = null!;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Range(1, int.MaxValue)]
        public int? MaxAttempts { get; set; }

        public DateTime? Deadline { get; set; }
    }
}

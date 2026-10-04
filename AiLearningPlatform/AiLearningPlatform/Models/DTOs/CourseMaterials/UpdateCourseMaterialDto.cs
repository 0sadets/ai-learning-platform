using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.CourseMaterials
{
    public class UpdateCourseMaterialDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = null!;

        public string? TextContent { get; set; }

        public string? Url { get; set; }

        public IFormFile? File { get; set; }
    }
}
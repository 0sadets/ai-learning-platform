using AiLearningPlatform.Models.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.CourseMaterials
{
    public class CreateCourseMaterialDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = null!;

        [Required]
        public CourseMaterialType Type { get; set; }

        public string? TextContent { get; set; }

        public string? Url { get; set; }

        public IFormFile? File { get; set; }
    }
}

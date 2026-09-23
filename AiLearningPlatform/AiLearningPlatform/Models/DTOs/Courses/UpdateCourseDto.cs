using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.Courses
{
    public class UpdateCourseDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = null!;

        [MaxLength(2000)]
        public string? Description { get; set; }
    }
}

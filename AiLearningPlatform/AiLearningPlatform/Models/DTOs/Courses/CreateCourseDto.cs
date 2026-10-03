using AiLearningPlatform.Models.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.Courses
{
    public class CreateCourseDto
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = null!;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Required]
        public CourseVisibility Visibility { get; set; }
            = CourseVisibility.Private;
    }
}

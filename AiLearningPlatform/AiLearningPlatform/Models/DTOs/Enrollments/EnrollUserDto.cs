using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.Enrollments
{
    public class EnrollUserDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
    }
}

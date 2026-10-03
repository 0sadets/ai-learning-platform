using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.CourseInvitations
{
    public class CreateCourseInvitationDto
    {
        [Required]
        [EmailAddress]
        [MaxLength(256)]
        public string Email { get; set; } = null!;
    }
}
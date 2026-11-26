using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.Enrollments
{
    public class EnrollmentDto
    {
        public int Id { get; set; }

        public int CourseId { get; set; }

        public int UserId { get; set; }

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public DateTime EnrolledAt { get; set; }

        public EnrollmentSource Source { get; set; }

        public string? AvatarUrl { get; set; }
    }
}
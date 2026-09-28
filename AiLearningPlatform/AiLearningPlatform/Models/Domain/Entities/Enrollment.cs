using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities
{
    public class Enrollment
    {
        public int Id { get; set; }

        public int CourseId { get; set; }

        public int UserId { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
        public EnrollmentSource Source { get; set; }
        = EnrollmentSource.AddedByTeacher;
        public Course Course { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;
    }
}

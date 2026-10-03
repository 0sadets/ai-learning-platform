using Microsoft.AspNetCore.Identity;

namespace AiLearningPlatform.Models.Domain.Entities
{
    public class ApplicationUser : IdentityUser<int>
    {
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateOnly? DateOfBirth { get; set; }
        public string? AvatarStorageKey { get; set; }
        public ICollection<Course> CreatedCourses { get; set; } = new List<Course>();
        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public ICollection<TestAttempt> TestAttempts { get; set; }
            = new List<TestAttempt>();



    }
}

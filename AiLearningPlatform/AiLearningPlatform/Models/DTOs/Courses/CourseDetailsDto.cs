using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.Courses
{
    public class CourseDetailsDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;
        public string? Description { get; set; }

        public int CreatedByUserId { get; set; }
        public string CreatedByUserName { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public bool IsArchived { get; set; }
        public CourseVisibility Visibility { get; set; }

        public string? ImageUrl { get; set; }

        public int StudentsCount { get; set; }
        public int MaterialsCount { get; set; }
        public int TestsCount { get; set; }
        public bool IsEnrolled { get; set; }

        public bool IsOwner { get; set; }
    }
}

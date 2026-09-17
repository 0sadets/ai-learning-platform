namespace AiLearningPlatform.Models.Domain.Entities
{
    public class Course
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public int CreatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsArchived { get; set; }

        public ApplicationUser CreatedByUser { get; set; } = null!;

        public ICollection<Enrollment> Enrollments { get; set; }
            = new List<Enrollment>();

        public ICollection<CourseMaterial> Materials { get; set; }
            = new List<CourseMaterial>();
        public ICollection<Test> Tests { get; set; }
            = new List<Test>();




    }
}

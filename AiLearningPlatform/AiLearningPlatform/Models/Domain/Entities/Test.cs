namespace AiLearningPlatform.Models.Domain.Entities
{
    public class Test
    {
        public int Id { get; set; }

        public int CourseId { get; set; }

        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public bool IsPublished { get; set; }
        public int? MaxAttempts { get; set; }
        public DateTime? Deadline { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsArchived { get; set; }

        public Course Course { get; set; } = null!;

        public ICollection<Question> Questions { get; set; }
            = new List<Question>();

        public ICollection<TestAttempt> Attempts { get; set; }
            = new List<TestAttempt>();
    }
}

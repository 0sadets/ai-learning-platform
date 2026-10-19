namespace AiLearningPlatform.Models.DTOs.Tests
{
    public class TestDto
    {
        public int Id { get; set; }
        public int CourseId { get; set; }

        public string Title { get; set; } = null!;
        public string? Description { get; set; }

        public bool IsPublished { get; set; }
        public bool IsArchived { get; set; }

        public int? MaxAttempts { get; set; }
        public DateTime? Deadline { get; set; }

        public int QuestionsCount { get; set; }
        public int TotalPoints { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public StudentTestProgressDto? StudentProgress { get; set; }
    }
}

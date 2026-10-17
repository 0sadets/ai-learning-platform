using AiLearningPlatform.Models.Domain.Entities;

namespace AiLearningPlatform.Models.DTOs.TestAttempts
{
    public class TestAttemptDto
    {
        public int Id { get; set; }

        public int TestId { get; set; }
        public string TestTitle { get; set; } = null!;

        public DateTime StartedAt { get; set; }

        public TestAttemptStatus Status { get; set; }

        public List<StudentTestQuestionDto> Questions
        { get; set; } = new();
    }
}

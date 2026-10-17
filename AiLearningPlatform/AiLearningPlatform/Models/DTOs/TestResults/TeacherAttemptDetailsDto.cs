using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.TestResults
{
    public class TeacherAttemptDetailsDto
    {
        public int AttemptId { get; set; }
        public int TestId { get; set; }

        public string TestTitle { get; set; } = null!;

        public int UserId { get; set; }

        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;

        public TestAttemptStatus Status { get; set; }

        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public int? Score { get; set; }
        public int? MaxScore { get; set; }
        public decimal? Percentage { get; set; }

        public List<TeacherQuestionResultDto> Questions
        { get; set; } = new();
    }
   
}

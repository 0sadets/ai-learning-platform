namespace AiLearningPlatform.Models.DTOs.TestResults
{
    public class TeacherStudentResultDto
    {
        public int UserId { get; set; }

        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;

        public int AttemptsCount { get; set; }

        public int? BestScore { get; set; }
        public int? BestMaxScore { get; set; }
        public decimal? BestPercentage { get; set; }

        public DateTime? LastCompletedAt { get; set; }

        public List<TeacherAttemptSummaryDto> Attempts
        { get; set; } = new();
    }
}

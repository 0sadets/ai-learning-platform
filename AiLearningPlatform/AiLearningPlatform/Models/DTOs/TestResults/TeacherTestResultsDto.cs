namespace AiLearningPlatform.Models.DTOs.TestResults
{
    public class TeacherTestResultsDto
    {
        public int TestId { get; set; }
        public string TestTitle { get; set; } = null!;

        public int StudentsCount { get; set; }

        public int TotalAttempts { get; set; }
        public int CompletedAttempts { get; set; }
        public int InProgressAttempts { get; set; }

        public List<TeacherStudentResultDto> Students
        { get; set; } = new();
    }
}

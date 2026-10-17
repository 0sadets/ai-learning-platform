namespace AiLearningPlatform.Models.DTOs.TestResults
{
    public class TeacherAnswerOptionResultDto
    {
        public int Id { get; set; }

        public string Text { get; set; } = null!;

        public int Order { get; set; }

        public bool IsCorrect { get; set; }

        public bool IsSelected { get; set; }
    }
}

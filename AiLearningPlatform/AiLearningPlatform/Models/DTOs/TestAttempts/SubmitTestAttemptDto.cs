using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.TestAttempts
{
    public class SubmitTestAttemptDto
    {
        [Required]
        public List<SubmitAnswerDto> Answers
        { get; set; } = new();
    }

    public class SubmitAnswerDto
    {
        public int QuestionId { get; set; }

        public List<int> SelectedOptionIds
        { get; set; } = new();
    }
}
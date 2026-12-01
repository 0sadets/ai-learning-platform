using AiLearningPlatform.Models.DTOs.TestQuestions;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ITestQuestionImportService
    {
        Task<QuestionImportPreviewDto> PreviewAsync(
            int courseId,
            int userId,
            IFormFile file,
            CancellationToken cancellationToken = default);
    }
}

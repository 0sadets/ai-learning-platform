using AiLearningPlatform.Models.DTOs.TestQuestions;

namespace AiLearningPlatform.Services.Interfaces;

public interface ITestQuestionExportService
{
    Task<QuestionExportFileDto> ExportAsync(
        int testId,
        int currentUserId,
        string format,
        CancellationToken cancellationToken = default);
}
using AiLearningPlatform.Models.DTOs.LearningAnalytics;

namespace AiLearningPlatform.Services.Interfaces;

public interface IStudentKnowledgeAnalyticsService
{
    Task<StudentKnowledgeAnalyticsDto> GetAsync(
        int courseId,
        int userId,
        CancellationToken cancellationToken = default);
}
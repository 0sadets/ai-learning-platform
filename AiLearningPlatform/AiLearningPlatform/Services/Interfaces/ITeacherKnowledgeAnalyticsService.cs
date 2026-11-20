using AiLearningPlatform.Models.DTOs.LearningAnalytics;

namespace AiLearningPlatform.Services.Interfaces;

public interface ITeacherKnowledgeAnalyticsService
{
    Task<TeacherKnowledgeAnalyticsDto> GetOverviewAsync(
        int courseId,
        int teacherUserId,
        CancellationToken cancellationToken = default);

    Task<StudentKnowledgeAnalyticsDto> GetStudentAsync(
        int courseId,
        int studentId,
        int teacherUserId,
        CancellationToken cancellationToken = default);

}
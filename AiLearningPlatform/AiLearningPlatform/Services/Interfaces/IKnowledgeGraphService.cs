using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeGraphService
{
    Task<CourseKnowledgeGraphDto> GetByCourseIdAsync(
        int courseId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int courseId,
        CancellationToken cancellationToken = default);
}

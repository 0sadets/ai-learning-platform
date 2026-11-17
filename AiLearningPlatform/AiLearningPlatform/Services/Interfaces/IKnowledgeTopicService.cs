using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeTopicService
{
    Task<CourseKnowledgeTopicsDto> GetByCourseIdAsync(
        int courseId,
        CancellationToken cancellationToken = default);


    Task<KnowledgeTopicDto> UpdateAsync(
        int courseId,
        int topicId,
        UpdateKnowledgeTopicDto request,
        CancellationToken cancellationToken = default);


    Task<KnowledgeTopicDto> CreateAsync(
        int courseId,
        CreateKnowledgeTopicDto request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int courseId,
        int topicId,
        int? transferToTopicId = null,
        CancellationToken cancellationToken = default);


}

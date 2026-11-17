namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record CourseKnowledgeTopicsDto(
    int GraphId,
    int CourseId,
    int GraphRevision,
    bool HasGeneratedTopics,
    bool IsCurrent,
    int TopicsCount,
    int CoveredConceptsCount,
    IReadOnlyList<KnowledgeTopicDto> Topics
);

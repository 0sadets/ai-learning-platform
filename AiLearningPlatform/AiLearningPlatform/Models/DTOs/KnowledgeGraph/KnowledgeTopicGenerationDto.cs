namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;


public sealed record KnowledgeTopicDto(
    int Id,
    string Name,
    string? Description,
    int Order,
    IReadOnlyList<int> ConceptIds,
    bool IsManuallyEdited
);


public sealed record KnowledgeTopicGenerationResultDto(
    int GraphId,
    int CourseId,
    int GraphRevision,
    int TopicsCount,
    int CoveredConceptsCount,
    IReadOnlyList<KnowledgeTopicDto> Topics
);


public sealed record UpdateKnowledgeTopicDto(
    string Name,
    string? Description,
    int Order,
    IReadOnlyList<int> ConceptIds
);
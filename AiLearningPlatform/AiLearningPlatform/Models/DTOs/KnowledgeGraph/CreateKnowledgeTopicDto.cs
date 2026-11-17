namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record CreateKnowledgeTopicDto(
    string Name,
    string? Description,
    int Order,
    IReadOnlyList<int> ConceptIds
);

namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record KnowledgeGraphSourceStatusDto(
    int GraphId,
    int CourseId,
    bool IsSourceCurrent,
    IReadOnlyList<int> SourceMaterialIds,
    IReadOnlyList<int> MissingMaterialIds);
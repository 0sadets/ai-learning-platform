namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record NewKnowledgeConceptMatchDto(
    string Key,
    string Name,
    string? Description,
    IReadOnlyList<int> MaterialIds,
    IReadOnlyList<string> EvidenceExcerpts);

public sealed record ExistingKnowledgeConceptMatchDto(
    int Id,
    string Name,
    string? Description,
    IReadOnlyList<int> MaterialIds,
    IReadOnlyList<string> EvidenceExcerpts);

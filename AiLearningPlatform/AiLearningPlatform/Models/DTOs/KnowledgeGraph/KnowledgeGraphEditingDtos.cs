using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record CreateKnowledgeConceptDto(
    string Name,
    string? Description,
    IReadOnlyList<int> TopicIds);

public sealed record UpdateKnowledgeConceptDto(
    string Name,
    string? Description);

public sealed record CreateKnowledgeRelationDto(
    int SourceConceptId,
    int TargetConceptId,
    KnowledgeRelationType Type);

public sealed record UpdateKnowledgeRelationDto(
    int SourceConceptId,
    int TargetConceptId,
    KnowledgeRelationType Type);
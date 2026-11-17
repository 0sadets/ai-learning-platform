using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record CourseKnowledgeGraphDto(
    int Id,
    int CourseId,
    int Revision,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<KnowledgeGraphConceptDto> Concepts,
    IReadOnlyList<KnowledgeGraphRelationDto> Relations
);

public sealed record KnowledgeGraphConceptDto(
    int Id,
    string Name,
    string NormalizedName,
    string? Description,
    bool IsManuallyEdited,
    IReadOnlyList<KnowledgeGraphConceptEvidenceDto> Evidences
);

public sealed record KnowledgeGraphConceptEvidenceDto(
    int Id,
    int MaterialId,
    string MaterialTitle,
    int ChunkIndex,
    string Excerpt
);

public sealed record KnowledgeGraphRelationDto(
    int Id,
    int SourceConceptId,
    int TargetConceptId,
    KnowledgeRelationType Type,
    bool IsManuallyEdited,
    IReadOnlyList<KnowledgeGraphRelationEvidenceDto> Evidences
);

public sealed record KnowledgeGraphRelationEvidenceDto(
    int Id,
    int MaterialId,
    string MaterialTitle,
    int ChunkIndex,
    string Excerpt,
    KnowledgeRelationEvidenceRole Role
);

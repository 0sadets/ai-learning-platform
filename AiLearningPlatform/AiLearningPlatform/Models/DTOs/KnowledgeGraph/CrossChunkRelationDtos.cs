using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record CrossChunkEvidenceDto(
    int MaterialId,
    int ChunkIndex,
    string Excerpt);

public sealed record CrossChunkConceptDto(
    string Key,
    string Name,
    string Description,
    IReadOnlyList<CrossChunkEvidenceDto> Evidences);

public sealed record CrossChunkExistingRelationDto(
    string SourceKey,
    string TargetKey,
    KnowledgeRelationType Type);

public sealed record CrossChunkRelationProposalDto(
    string SourceKey,
    string TargetKey,
    KnowledgeRelationType Type,
    CrossChunkEvidenceDto SourceEvidence,
    CrossChunkEvidenceDto TargetEvidence,
    string Reason);


public sealed record CrossChunkSourceDto(
    int MaterialId,
    int ChunkIndex,
    string Text);

using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class KnowledgeRelationEvidence
{
    public int Id { get; set; }

    public int KnowledgeRelationId { get; set; }
    public KnowledgeRelation Relation { get; set; } = null!;

    public int CourseMaterialId { get; set; }
    public CourseMaterial Material { get; set; } = null!;

    public int ChunkIndex { get; set; }

    public string Excerpt { get; set; } = null!;

    public KnowledgeRelationEvidenceRole Role { get; set; }
}

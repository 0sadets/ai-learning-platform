using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class KnowledgeRelation
{
    public int Id { get; set; }

    public int SourceConceptId { get; set; }

    public KnowledgeConcept SourceConcept { get; set; } = null!;

    public int TargetConceptId { get; set; }

    public KnowledgeConcept TargetConcept { get; set; } = null!;

    public KnowledgeRelationType Type { get; set; }

    public int? SourceMaterialId { get; set; }

    public CourseMaterial? SourceMaterial { get; set; }

    public int? SourceChunkIndex { get; set; }

    public string? EvidenceExcerpt { get; set; }
    public bool IsManuallyEdited { get; set; } = false;

    public ICollection<KnowledgeRelationEvidence> Evidences
    { get; set; } = new List<KnowledgeRelationEvidence>();

}

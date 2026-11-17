namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class KnowledgeConceptEvidence
{
    public int Id { get; set; }

    public int KnowledgeConceptId { get; set; }

    public KnowledgeConcept Concept { get; set; } = null!;

    public int CourseMaterialId { get; set; }

    public CourseMaterial Material { get; set; } = null!;

    public int ChunkIndex { get; set; }

    public string Excerpt { get; set; } = null!;
}

namespace AiLearningPlatform.Models.Domain.Entities;

public class KnowledgeTopicConcept
{
    public int KnowledgeTopicId { get; set; }

    public KnowledgeTopic Topic { get; set; } = null!;

    public int KnowledgeConceptId { get; set; }

    public KnowledgeConcept Concept { get; set; } = null!;
}

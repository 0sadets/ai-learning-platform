namespace AiLearningPlatform.Models.Domain.Entities;

public class KnowledgeTopic
{
    public int Id { get; set; }

    public int CourseKnowledgeGraphId { get; set; }

    public CourseKnowledgeGraph CourseKnowledgeGraph
    { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public string NormalizedName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsManuallyEdited { get; set; } = false;

    public int Order { get; set; }

    public bool IsActive { get; set; } = true;

    public int LastSeenRevision { get; set; }

    public ICollection<KnowledgeTopicConcept> ConceptLinks
    { get; set; } = new List<KnowledgeTopicConcept>();
}

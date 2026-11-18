namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class KnowledgeConcept
{
    public int Id { get; set; }

    public int CourseKnowledgeGraphId { get; set; }

    public CourseKnowledgeGraph Graph { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string NormalizedName { get; set; } = null!;

    public string? Description { get; set; }
    public bool IsManuallyEdited { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public int LastSeenRevision { get; set; }

    public ICollection<QuestionKnowledgeConcept> QuestionLinks
    { get; set; } = new List<QuestionKnowledgeConcept>();

}

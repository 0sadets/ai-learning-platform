using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities;

public class QuestionKnowledgeConcept
{
    public int QuestionId { get; set; }

    public int KnowledgeConceptId { get; set; }

    public QuestionConceptLinkSource Source { get; set; }
        = QuestionConceptLinkSource.Manual;

    public bool IsConfirmed { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }
        = DateTime.UtcNow;

    public Question Question { get; set; } = null!;

    public KnowledgeConcept KnowledgeConcept { get; set; } = null!;
}
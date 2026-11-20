namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class TestAttemptConceptAssessment
{
    public long Id { get; set; }

    public int TestAttemptId { get; set; }
    public int QuestionId { get; set; }
    public int KnowledgeConceptId { get; set; }

    public int QuestionPoints { get; set; }
    public int LinkedConceptsCount { get; set; }

    public bool IsAnswered { get; set; }
    public bool IsCorrect { get; set; }

    public int? GraphRevision { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
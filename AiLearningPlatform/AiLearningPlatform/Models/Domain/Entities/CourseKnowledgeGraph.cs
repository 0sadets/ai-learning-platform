namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class CourseKnowledgeGraph
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    public Course Course { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public int Revision { get; set; }

    public string SourceMaterialIdsJson { get; set; } = "[]";

    public string? SourceContentHash { get; set; }

}

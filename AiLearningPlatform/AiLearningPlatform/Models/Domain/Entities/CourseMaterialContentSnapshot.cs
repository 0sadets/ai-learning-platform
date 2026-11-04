
namespace AiLearningPlatform.Models.Domain.Entities;

public sealed class CourseMaterialContentSnapshot
{
    public int Id { get; set; }

    public int CourseMaterialId { get; set; }

    public CourseMaterial CourseMaterial { get; set; } = null!;

    public string SourceUrl { get; set; } = null!;

    public string StorageKey { get; set; } = null!;

    public string ContentSha256 { get; set; } = null!;

    public int CharacterCount { get; set; }

    public DateTime FetchedAtUtc { get; set; }
}


namespace AiLearningPlatform.Services.Interfaces;

public enum LinkResourceKind
{
    Html = 1,
    Pdf = 2,
    Txt = 3,
    Docx = 4
}

public sealed record FetchedLinkResource(
    LinkResourceKind Kind,
    string? Html,
    byte[]? Bytes);

public sealed record PreparedLinkContent(
    LinkResourceKind Kind,
    string? Text,
    byte[]? Bytes);

namespace AiLearningPlatform.Services.Interfaces;

public interface ILinkLearningContentService
{
    Task<PreparedLinkContent> ExtractAsync(
        string url,
        CancellationToken cancellationToken = default);
}

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ILinkContentFetcher
    {
        Task<FetchedLinkResource> FetchAsync(
            string url,
            CancellationToken cancellationToken = default);

        Task<string> FetchHtmlAsync(
            string url,
            CancellationToken cancellationToken = default);
    }
}

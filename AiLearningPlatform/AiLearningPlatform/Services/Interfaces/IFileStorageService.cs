namespace AiLearningPlatform.Services.Interfaces
{
    public interface IFileStorageService
    {
        Task<string> UploadAsync(
           IFormFile file,
           string storageKey);

        Task DeleteAsync(string storageKey);

        string GetPresignedUrl(
            string storageKey,
            TimeSpan? expiration = null);


        Task<byte[]> DownloadAsync(
            string storageKey,
            CancellationToken cancellationToken = default);

    }
}

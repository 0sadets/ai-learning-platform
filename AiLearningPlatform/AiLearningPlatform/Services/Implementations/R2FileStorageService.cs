using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Services.Interfaces;
using Amazon.S3.Model;
using Amazon.S3;
using Microsoft.Extensions.Options;

namespace AiLearningPlatform.Services.Implementations
{
    public class R2FileStorageService: IFileStorageService
    {
        private readonly IAmazonS3 _s3;
        private readonly CloudflareR2Options _options;

        public R2FileStorageService(
            IAmazonS3 s3,
            IOptions<CloudflareR2Options> options)
        {
            _s3 = s3;
            _options = options.Value;
        }


        public async Task<string> UploadAsync(
            IFormFile file,
            string storageKey)
        {
            await using var stream = file.OpenReadStream();

            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            var contentType = extension switch
            {
                ".txt" => "text/plain; charset=utf-8",
                _ => file.ContentType
            };

            var request = new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = storageKey,
                InputStream = stream,
                ContentType = contentType,
                UseChunkEncoding = false
            };

            await _s3.PutObjectAsync(request);

            return storageKey;
        }


        public async Task DeleteAsync(string storageKey)
        {
            var request = new DeleteObjectRequest
            {
                BucketName = _options.BucketName,
                Key = storageKey
            };

            await _s3.DeleteObjectAsync(request);
        }


        public string GetPresignedUrl(
            string storageKey,
            TimeSpan? expiration = null)
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _options.BucketName,
                Key = storageKey,
                Verb = HttpVerb.GET,
                Expires = DateTime.UtcNow.Add(
                    expiration ?? TimeSpan.FromMinutes(10))
            };

            var extension = Path.GetExtension(storageKey)
                .ToLowerInvariant();

            if (extension == ".txt")
            {
                request.ResponseHeaderOverrides.ContentType =
                    "text/plain; charset=utf-8";
            }

            return _s3.GetPreSignedURL(request);
        }



        public async Task<byte[]> DownloadAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(storageKey))
                throw new ArgumentException(
                    "Ключ файлу не може бути порожнім.",
                    nameof(storageKey));

            const int maxFileBytes = 20 * 1024 * 1024;

            var request = new GetObjectRequest
            {
                BucketName = _options.BucketName,
                Key = storageKey
            };

            using var response = await _s3.GetObjectAsync(
                request,
                cancellationToken);

            using var memoryStream = new MemoryStream();

            var buffer = new byte[81920];

            int bytesRead;

            while ((bytesRead = await response.ResponseStream.ReadAsync(
                       buffer.AsMemory(),
                       cancellationToken)) > 0)
            {
                if (memoryStream.Length + bytesRead > maxFileBytes)
                {
                    throw new InvalidOperationException(
                        "Файл перевищує допустимий розмір 20 МБ.");
                }

                await memoryStream.WriteAsync(
                    buffer.AsMemory(0, bytesRead),
                    cancellationToken);
            }

            return memoryStream.ToArray();
        }

    }
}

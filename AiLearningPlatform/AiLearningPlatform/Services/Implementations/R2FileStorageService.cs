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

            var request = new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = storageKey,
                InputStream = stream,
                ContentType = file.ContentType,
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

            return _s3.GetPreSignedURL(request);
        }
    }
}

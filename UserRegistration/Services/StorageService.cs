using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Microsoft.Extensions.Options;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class StorageUnavailableException : Exception
    {
        public StorageUnavailableException()
            : base("Object storage is not configured.")
        {
        }
    }

    public record StoredObject(string ContentType, long Size);

    public class StorageService
    {
        private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/png", "image/jpeg", "image/gif", "image/webp",
            "application/pdf", "text/plain", "application/zip",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

        private readonly IAmazonS3? _s3;
        private readonly StorageSetting _settings;

        public StorageService(IOptions<StorageSetting> settings)
        {
            _settings = settings.Value;

            IsConfigured =
                !string.IsNullOrWhiteSpace(_settings.ServiceUrl) &&
                !string.IsNullOrWhiteSpace(_settings.Bucket) &&
                !string.IsNullOrWhiteSpace(_settings.AccessKey) &&
                !string.IsNullOrWhiteSpace(_settings.SecretKey);

            if (!IsConfigured) return;

            var config = new AmazonS3Config
            {
                ServiceURL = _settings.ServiceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = _settings.Region
            };

            _s3 = new AmazonS3Client(_settings.AccessKey, _settings.SecretKey, config);
        }

        public bool IsConfigured { get; }

        public long MaxBytes => _settings.MaxBytes;

        private IAmazonS3 Client => _s3 ?? throw new StorageUnavailableException();

        public static bool IsAllowed(string contentType) => Allowed.Contains(contentType);

        public static bool IsImage(string contentType) =>
            contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);

        public static string KeyFor(string conversationId, string fileName)
        {
            var extension = Path.GetExtension(fileName);

            if (extension.Length > 10 || extension.Any(c => !char.IsLetterOrDigit(c) && c != '.'))
                extension = string.Empty;

            return $"{conversationId}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        }

        public static string ConversationOf(string key)
        {
            var slash = key.IndexOf('/');

            return slash <= 0 ? string.Empty : key[..slash];
        }

        public async Task EnsureBucketAsync(CancellationToken cancellationToken)
        {
            if (await AmazonS3Util.DoesS3BucketExistV2Async(Client, _settings.Bucket)) return;

            await Client.PutBucketAsync(new PutBucketRequest { BucketName = _settings.Bucket },
                cancellationToken);
        }

        public (string Url, DateTime ExpiresAt) PresignPut(string key, string contentType)
        {
            var expires = DateTime.UtcNow.AddMinutes(_settings.UploadUrlMinutes);

            var url = Client.GetPreSignedURL(new GetPreSignedUrlRequest
            {
                BucketName = _settings.Bucket,
                Key = key,
                Verb = HttpVerb.PUT,
                ContentType = contentType,
                Expires = expires
            });

            return (url, expires);
        }

        public string PresignGet(string key, string fileName, string contentType)
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _settings.Bucket,
                Key = key,
                Verb = HttpVerb.GET,
                Expires = DateTime.UtcNow.AddMinutes(_settings.DownloadUrlMinutes)
            };

            var disposition = IsImage(contentType) ? "inline" : "attachment";

            request.ResponseHeaderOverrides.ContentDisposition =
                $"{disposition}; filename=\"{Path.GetFileName(fileName)}\"";

            request.ResponseHeaderOverrides.ContentType = contentType;

            return Client.GetPreSignedURL(request);
        }

        public async Task<StoredObject?> DescribeAsync(string key)
        {
            try
            {
                var metadata = await Client.GetObjectMetadataAsync(_settings.Bucket, key);

                return new StoredObject(metadata.Headers.ContentType ?? string.Empty,
                    metadata.ContentLength);
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public async Task DeleteAsync(string key)
        {
            try
            {
                await Client.DeleteObjectAsync(_settings.Bucket, key);
            }
            catch (AmazonS3Exception)
            {
            }
        }
    }
}
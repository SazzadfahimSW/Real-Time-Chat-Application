namespace UserRegistration.Models
{
    public class StorageSetting
    {
        public string ServiceUrl { get; set; } = string.Empty;
        public string Region { get; set; } = "us-east-1";
        public string Bucket { get; set; } = string.Empty;
        public string AccessKey { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public long MaxBytes { get; set; } = 10 * 1024 * 1024;
        public int UploadUrlMinutes { get; set; } = 10;
        public int DownloadUrlMinutes { get; set; } = 15;
    }
}
namespace UserRegistration.Services
{
    public class StorageInitializer : IHostedService
    {
        private readonly StorageService _storage;
        private readonly ILogger<StorageInitializer> _logger;

        public StorageInitializer(StorageService storage, ILogger<StorageInitializer> logger)
        {
            _storage = storage;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (!_storage.IsConfigured)
            {
                _logger.LogWarning(
                    "Object storage is not configured; attachments are disabled");

                return;
            }

            try
            {
                await _storage.EnsureBucketAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not reach object storage; uploads will fail");
            }
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
namespace UserRegistration.Services
{
    public class PresenceStartupCleanup : IHostedService
    {
        private readonly PresenceTracker _presence;

        public PresenceStartupCleanup(PresenceTracker presence)
        {
            _presence = presence;
        }

        public Task StartAsync(CancellationToken cancellationToken) =>
            _presence.ClearStaleConnectionsAsync();

        public Task StopAsync(CancellationToken cancellationToken) =>
            _presence.ClearStaleConnectionsAsync();
    }
}
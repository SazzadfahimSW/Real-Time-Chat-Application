using StackExchange.Redis;

namespace UserRegistration.Services
{
    public class PresenceTracker
    {
        private const string OnlineUsersKey = "presence:online";

        private readonly IConnectionMultiplexer _redis;
        private readonly string _instanceId;

        public PresenceTracker(IConnectionMultiplexer redis, IConfiguration configuration)
        {
            _redis = redis;
            _instanceId = configuration["Presence:InstanceId"] ?? "default";
        }

        public async Task<bool> ConnectAsync(string userName, string connectionId)
        {
            var db = _redis.GetDatabase();

            await db.SetAddAsync(UserKey(userName), connectionId);
            await db.SetAddAsync(InstanceKey, Entry(userName, connectionId));

            if (await db.SetLengthAsync(UserKey(userName)) != 1) return false;

            await db.SetAddAsync(OnlineUsersKey, userName);
            return true;
        }

        public async Task<bool> DisconnectAsync(string userName, string connectionId)
        {
            var db = _redis.GetDatabase();

            await db.SetRemoveAsync(UserKey(userName), connectionId);
            await db.SetRemoveAsync(InstanceKey, Entry(userName, connectionId));

            if (await db.SetLengthAsync(UserKey(userName)) != 0) return false;

            await db.SetRemoveAsync(OnlineUsersKey, userName);
            return true;
        }

        public async Task<string[]> OnlineUsersAsync()
        {
            var members = await _redis.GetDatabase().SetMembersAsync(OnlineUsersKey);

            return members.Select(x => x.ToString()).OrderBy(x => x).ToArray();
        }

        public async Task<string[]> ConnectionsForAsync(string userName)
        {
            var members = await _redis.GetDatabase().SetMembersAsync(UserKey(userName));

            return members.Select(x => x.ToString()).ToArray();
        }

        public async Task ClearStaleConnectionsAsync()
        {
            var db = _redis.GetDatabase();
            var entries = await db.SetMembersAsync(InstanceKey);

            foreach (var entry in entries)
            {
                var parts = entry.ToString().Split('|', 2);

                if (parts.Length != 2) continue;

                await DisconnectAsync(parts[0], parts[1]);
            }

            await db.KeyDeleteAsync(InstanceKey);
        }

        private string InstanceKey => $"presence:instance:{_instanceId}";

        private static string Entry(string userName, string connectionId) =>
            $"{userName}|{connectionId}";

        private static string UserKey(string userName) =>
            $"presence:user:{userName.ToLowerInvariant()}";
    }
}
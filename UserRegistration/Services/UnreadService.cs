using StackExchange.Redis;

namespace UserRegistration.Services
{
    public class UnreadService
    {
        private readonly IConnectionMultiplexer _redis;

        public UnreadService(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public Task IncrementAsync(string userName, string conversationId) =>
            _redis.GetDatabase().HashIncrementAsync(Key(userName), conversationId, 1);

        public async Task<Dictionary<string, long>> CountsAsync(string userName)
        {
            var entries = await _redis.GetDatabase().HashGetAllAsync(Key(userName));

            return entries.ToDictionary(x => x.Name.ToString(), x => (long)x.Value);
        }

        public Task<bool> ClearAsync(string userName, string conversationId) =>
            _redis.GetDatabase().HashDeleteAsync(Key(userName), conversationId);

        private static string Key(string userName) => $"unread:{userName.ToLowerInvariant()}";
    }
}
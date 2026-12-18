using Microsoft.Extensions.Options;
using MongoDB.Driver;
using UserRegistration.Helpers;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class UserService
    {
        private readonly IMongoCollection<User> _usersCollection;

        public UserService(IOptions<DatabaseSetting> dbSetting)
        {
            var client = new MongoClient(dbSetting.Value.ConnectionString);
            var db = client.GetDatabase(dbSetting.Value.DatabaseName);
            _usersCollection = db.GetCollection<User>(dbSetting.Value.UserCollectionName);
        }

        public IMongoCollection<User> Users() => _usersCollection;

        public async Task CreateAsync(User newUser) =>
            await _usersCollection.InsertOneAsync(newUser);

        public async Task<List<User>> GetAsync() =>
            await _usersCollection.Find(_ => true).ToListAsync();

        public async Task<User?> GetAsync(string id) =>
            await _usersCollection.Find(x => x.Id == id).FirstOrDefaultAsync();

        public async Task UpdateAsync(User updatedUser) =>
            await _usersCollection.ReplaceOneAsync(x => x.Id == updatedUser.Id, updatedUser);

        public async Task RemoveAsync(string id) =>
            await _usersCollection.DeleteOneAsync(x => x.Id == id);

        public async Task<User?> FindByUserNameAsync(string? userName)
        {
            if (string.IsNullOrWhiteSpace(userName)) return null;

            var lowered = userName.ToLowerInvariant();

            return await _usersCollection
                .Find(x => x.UserName!.ToLower() == lowered)
                .FirstOrDefaultAsync();
        }

        public async Task<User?> ValidateLoginAsync(LoginModel login)
        {
            var user = await FindByUserNameAsync(login.UserName);

            if (user is null) return null;

            if (!PasswordHash.Verify(login.Password!, user.Password, out var needsUpgrade))
                return null;

            if (needsUpgrade)
            {
                user.Password = PasswordHash.Create(login.Password!);
                await UpdateAsync(user);
            }

            return user;
        }
    }
}
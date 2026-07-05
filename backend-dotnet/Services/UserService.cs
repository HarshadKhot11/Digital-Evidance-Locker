using backend_dotnet.Models;
using MongoDB.Driver;

namespace backend_dotnet.Services
{
    public class UserService : IUserService
    {
        private readonly MongoDbService _mongoDbService;

        public UserService(MongoDbService mongoDbService)
        {
            _mongoDbService = mongoDbService;
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _mongoDbService.Users
                .Find(u => u.Email == email)
                .FirstOrDefaultAsync();
        }

        public async Task UpdateUserAsync(User user)
{
    var filter = Builders<User>.Filter.Eq(u => u.Id, user.Id); // <-- changed _id -> Id
    await _mongoDbService.Users.ReplaceOneAsync(filter, user);
}
    }
}
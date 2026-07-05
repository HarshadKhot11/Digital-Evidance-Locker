using backend_dotnet.Models;

namespace backend_dotnet.Services
{
    public interface IUserService
    {
        Task<User?> GetUserByEmailAsync(string email);
        Task UpdateUserAsync(User user);
    }
}
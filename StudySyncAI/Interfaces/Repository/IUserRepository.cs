using StudySyncAI.Entities;

namespace StudySyncAI.Interfaces.Repository;

public interface IUserRepository
{
    Task<User?> GetUserAsync(string userId);
    Task AddUserAsync(User user);
    Task UpdateUserAsync(User user);
}
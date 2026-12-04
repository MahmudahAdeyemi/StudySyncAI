using StudySyncAI.Data;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Implementation.Repository;

public class UserRepository(MyContext context) : IUserRepository
{
    public async Task<User?> GetUserAsync(string userId)
    {
        return context.Users.FirstOrDefault(x => x.Id == userId);
    }

    public async Task AddUserAsync(User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();
    }
}
using Microsoft.EntityFrameworkCore;
using StudySyncAI.Data;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Implementation.Repository;

public class UserRepository(MyContext context) : IUserRepository
{
    public async Task<User?> GetUserAsync(string userId)
    {
        return await context.Users.FirstOrDefaultAsync(x => x.Id == userId);
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        return await context.Users.FirstOrDefaultAsync(x => x.Email == email);
    }

    public async Task AddUserAsync(User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();
    }

    public async Task UpdateUserAsync(User user)
    {
        context.Users.Update(user);
        await context.SaveChangesAsync();
    }
}
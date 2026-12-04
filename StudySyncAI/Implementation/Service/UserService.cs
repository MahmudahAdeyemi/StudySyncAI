using StudySyncAI.DTOs;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class UserService(IUserRepository repository) : IUserService
{
    public async Task<UserDto> GetOrCreateUserAsync(string userId, string name)
    {
        var existing = await repository.GetUserAsync(userId);
 
        if (existing is not null)
        {
            if (!string.IsNullOrWhiteSpace(name) && existing.Name != name)
            {
                existing.Name = name;
                await repository.UpdateUserAsync(existing);   // previously the new name was never saved
            }
 
            return new UserDto
            {
                UserId = existing.Id,
                Name = existing.Name,
                CreatedAt = existing.CreatedAt,
                IsReturning = true
            };
        }
 
        var newUser = new User
        {
            Id = userId,
            Name = name ?? "Anonymous",
            CreatedAt = DateTime.UtcNow
        };
 
        await repository.AddUserAsync(newUser);
 
        return new UserDto
        {
            UserId = newUser.Id,
            Name = newUser.Name,
            CreatedAt = newUser.CreatedAt,
            IsReturning = false
        };
    }
}
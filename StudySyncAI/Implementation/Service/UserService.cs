using StudySyncAI.DTOs;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class UserService(IUserRepository repository) : IUserService
{
    public async Task<UserDto> GetOrCreateUserAsync(string userId, string name, string? institution = null)
    {
        var existing = await repository.GetUserAsync(userId);
 
        if (existing is not null)
        {
            var changed = false;
            if (!string.IsNullOrWhiteSpace(name) && existing.Name != name)
            {
                existing.Name = name;
                changed = true;
            }
            if (!string.IsNullOrWhiteSpace(institution) && existing.Institution != institution.Trim())
            {
                existing.Institution = institution.Trim();
                changed = true;
            }
            if (changed)
                await repository.UpdateUserAsync(existing);
 
            return new UserDto
            {
                UserId = existing.Id,
                Name = existing.Name,
                Institution = existing.Institution,
                Email = existing.Email,
                IsRegistered = existing.IsRegistered,
                CreatedAt = existing.CreatedAt,
                IsReturning = true
            };
        }
 
        var newUser = new User
        {
            Id = userId,
            Name = string.IsNullOrWhiteSpace(name) ? "Anonymous" : name,
            Institution = string.IsNullOrWhiteSpace(institution) ? null : institution.Trim(),
            CreatedAt = DateTime.UtcNow
        };
 
        await repository.AddUserAsync(newUser);
 
        return new UserDto
        {
            UserId = newUser.Id,
            Name = newUser.Name,
            Institution = newUser.Institution,
            Email = newUser.Email,
            IsRegistered = newUser.IsRegistered,
            CreatedAt = newUser.CreatedAt,
            IsReturning = false
        };
    }
}
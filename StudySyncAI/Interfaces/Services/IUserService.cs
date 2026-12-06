using StudySyncAI.DTOs;
using StudySyncAI.Entities;

namespace StudySyncAI.Interfaces.Services;

public interface IUserService
{
    Task<UserDto> GetOrCreateUserAsync(string userId, string name, string? institution = null);
}
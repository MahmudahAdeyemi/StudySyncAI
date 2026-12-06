using StudySyncAI.DTOs;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Interfaces.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestModel request);
    Task<AuthResponseDto> LoginAsync(LoginRequestModel request);
}

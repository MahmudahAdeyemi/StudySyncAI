using StudySyncAI.DTOs;

namespace StudySyncAI.Interfaces.Services;

public interface IAssistantService
{
    Task<AssistantResponseDto> HandleMessage(string userId, string message, string name, string? institution = null);
}
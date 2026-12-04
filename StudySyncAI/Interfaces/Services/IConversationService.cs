using StudySyncAI.DTOs;

namespace StudySyncAI.Interfaces.Services;

public interface IConversationService
{
    Task<List<ConversationDto>> GetRecentAsync(string userId);
}
using StudySyncAI.DTOs;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class ConversationService(IConversationRepository conversationRepository) : IConversationService
{
    public async Task<List<ConversationDto>> GetRecentAsync(string userId)
    {
        var convos = await conversationRepository.GetRecentByUserIdAsync(userId);
 
        return convos
            .OrderBy(c => c.CreatedAt) // show oldest first in chat
            .TakeLast(40)              // last 20 exchanges (40 messages)
            .Select(c => new ConversationDto
            {
                Role = c.Role,
                Message = c.Message,
                CreatedAt = c.CreatedAt
            })
            .ToList();
    }
}
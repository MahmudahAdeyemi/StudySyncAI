using StudySyncAI.Entities;

namespace StudySyncAI.Interfaces.Repository;

public interface IConversationRepository
{
    Task AddAsync(Conversation conversation);
    Task<List<Conversation>> GetRecentByUserIdAsync(string userId);
}
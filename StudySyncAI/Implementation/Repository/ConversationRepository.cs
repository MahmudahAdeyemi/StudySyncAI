using Microsoft.EntityFrameworkCore;
using StudySyncAI.Data;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Implementation.Repository;

public class ConversationRepository(MyContext context) : IConversationRepository
{
    
    public async Task AddAsync(Conversation conversation)
    {
        await context.Conversations.AddAsync(conversation);
        await context.SaveChangesAsync();
    }

    public async Task<List<Conversation>> GetRecentByUserIdAsync(string userId)
    {
        return await context.Conversations
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }
}
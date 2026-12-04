using Microsoft.EntityFrameworkCore;
using StudySyncAI.Data;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Implementation.Repository;

public class QuizRepository(MyContext context) : IQuizRepository
{
    public async Task<QuizSession> AddAsync(QuizSession session)
    {
        await context.QuizSessions.AddAsync(session);
        await context.SaveChangesAsync();
        return session;
    }

    public async Task<QuizSession?> GetByIdAsync(int id)
    {
        return await context.QuizSessions.FirstOrDefaultAsync(q => q.Id == id);
    }

    public async Task UpdateAsync(QuizSession session)
    {
        context.QuizSessions.Update(session);
        await context.SaveChangesAsync();
    }

    public async Task<List<QuizSession>> GetByUserIdAsync(string userId)
    {
        return await context.QuizSessions
            .Where(q => q.UserId == userId)
            .OrderByDescending(q => q.CreatedAt)
            .ToListAsync();
    }
}
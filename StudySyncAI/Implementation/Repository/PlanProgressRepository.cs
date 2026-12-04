using Microsoft.EntityFrameworkCore;
using StudySyncAI.Data;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Implementation.Repository;

public class PlanProgressRepository(MyContext context) : IPlanProgressRepository
{
    public async Task<PlanProgress?> GetAsync(string userId, string planDay, string courseName)
    {
        return await context.PlanProgresses
            .FirstOrDefaultAsync(p =>
                p.UserId == userId &&
                p.PlanDay == planDay &&
                p.CourseName == courseName);
    }
 
    public async Task<List<PlanProgress>> GetByUserIdAsync(string userId)
    {
        return await context.PlanProgresses
            .Where(p => p.UserId == userId)
            .ToListAsync();
    }
 
    public async Task UpsertAsync(string userId, string planDay, string courseName, bool isDone)
    {
        var existing = await GetAsync(userId, planDay, courseName);
 
        if (existing is null)
        {
            await context.PlanProgresses.AddAsync(new PlanProgress
            {
                UserId = userId,
                PlanDay = planDay,
                CourseName = courseName,
                IsDone = isDone,
                MarkedAt = DateTime.UtcNow
            });
        }
        else
        {
            existing.IsDone = isDone;
            existing.MarkedAt = DateTime.UtcNow;
            context.PlanProgresses.Update(existing);
        }
 
        await context.SaveChangesAsync();
    }
}

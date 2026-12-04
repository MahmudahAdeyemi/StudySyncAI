using Microsoft.EntityFrameworkCore;
using StudySyncAI.Data;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Implementation.Repository;

public class StudyPlanRepository(MyContext context) : IStudyPlanRepository
{
    public async Task AddAsync(StudyPlan plan)
    {
        await context.StudyPlans.AddAsync(plan);
        await context.SaveChangesAsync();
    }

    public async Task<StudyPlan?> GetLatestByUserIdAsync(string userId)
    {
        return await context.StudyPlans
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<List<StudyPlan>> GetByUserIdAsync(string userId)
    {
        return await context.StudyPlans
            .Where(x => x.UserId == userId)
            .ToListAsync();
    }
}
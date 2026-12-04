using StudySyncAI.DTOs;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class PlanProgressService(IPlanProgressRepository progressRepo) : IPlanProgressService
{
    public async Task MarkAsync(string userId, string planDay, string courseName, bool isDone)
    {
        await progressRepo.UpsertAsync(userId, planDay, courseName, isDone);
    }
 
    public async Task<List<PlanProgressDto>> GetProgressAsync(string userId)
    {
        var records = await progressRepo.GetByUserIdAsync(userId);
        return records.Select(p => new PlanProgressDto
        {
            PlanDay = p.PlanDay,
            CourseName = p.CourseName,
            IsDone = p.IsDone
        }).ToList();
    }
}
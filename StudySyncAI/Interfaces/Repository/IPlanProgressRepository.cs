using StudySyncAI.Entities;

namespace StudySyncAI.Interfaces.Repository;

public interface IPlanProgressRepository
{
    Task<PlanProgress?> GetAsync(string userId, string planDay, string courseName);
    Task<List<PlanProgress>> GetByUserIdAsync(string userId);
    Task UpsertAsync(string userId, string planDay, string courseName, bool isDone);
}
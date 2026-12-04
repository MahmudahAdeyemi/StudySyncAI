using StudySyncAI.DTOs;

namespace StudySyncAI.Interfaces.Services;

public interface IPlanProgressService
{
    Task MarkAsync(string userId, string planDay, string courseName, bool isDone);
    Task<List<PlanProgressDto>> GetProgressAsync(string userId);
}
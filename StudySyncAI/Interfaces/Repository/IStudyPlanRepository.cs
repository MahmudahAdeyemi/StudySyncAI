using StudySyncAI.Entities;

namespace StudySyncAI.Interfaces.Repository;

public interface IStudyPlanRepository
{
    Task AddAsync(StudyPlan plan);
    Task<StudyPlan?> GetLatestByUserIdAsync(string userId);
    Task<List<StudyPlan>> GetByUserIdAsync(string userId);
}
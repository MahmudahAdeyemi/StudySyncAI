using StudySyncAI.DTOs;

namespace StudySyncAI.Interfaces.Services;

public interface IStudyPlanService
{
    Task<StudyPlanDto?> GetLatestPlanAsync(string userId);
    Task<List<StudyPlanSummaryDto>> GetPlanHistoryAsync(string userId);
}
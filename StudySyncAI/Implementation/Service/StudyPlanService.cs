using StudySyncAI.DTOs;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class StudyPlanService(IStudyPlanRepository studyPlanRepo) : IStudyPlanService
{
    public async Task<StudyPlanDto?> GetLatestPlanAsync(string userId)
    {
        var plan = await studyPlanRepo.GetLatestByUserIdAsync(userId);
        if (plan is null) return null;

        return new StudyPlanDto
        {
            Id = plan.Id,
            PlanText = plan.PlanText,
            PlanJson = plan.PlanJson,
            StartDate = plan.StartDate,
            DurationInDays = plan.DurationInDays,
            CreatedAt = plan.CreatedAt
        };
    }
    public async Task<List<StudyPlanSummaryDto>> GetPlanHistoryAsync(string userId)
    {
        var plans = await studyPlanRepo.GetByUserIdAsync(userId);
 
        return plans
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new StudyPlanSummaryDto
            {
                Id = p.Id,
                CreatedAt = p.CreatedAt,
                DurationInDays = p.DurationInDays
            })
            .ToList();
    }
}
using Microsoft.AspNetCore.Mvc;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Controllers;
[ApiController]
[Route("api/[controller]")]
public class StudyPlanController(IStudyPlanService studyPlanService) : ControllerBase
{
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetLatestPlan(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");
 
        var plan = await studyPlanService.GetLatestPlanAsync(userId);
        if (plan is null) return NotFound("No study plan found for this user");
 
        return Ok(plan);
    }
 
    // GET api/studyplan/{userId}/history
    // Returns all past plans (for a history view)
    [HttpGet("{userId}/history")]
    public async Task<IActionResult> GetPlanHistory(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");
 
        var history = await studyPlanService.GetPlanHistoryAsync(userId);
        return Ok(history);
    }
}
using Microsoft.AspNetCore.Mvc;
using StudySyncAI.Interfaces.Services;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlanProgressController(IPlanProgressService progressService) : ControllerBase
{
    [HttpPost("mark")]
    public async Task<IActionResult> Mark([FromBody] MarkProgressRequestModel request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest("UserId is required");
 
        await progressService.MarkAsync(
            request.UserId,
            request.PlanDay,
            request.CourseName,
            request.IsDone);
 
        return Ok(new { success = true });
    }
 
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetProgress(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");
 
        var progress = await progressService.GetProgressAsync(userId);
        return Ok(progress);
    }
}
using Microsoft.AspNetCore.Mvc;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Controllers;
[ApiController]
[Route("api/[controller]")]
public class UserController(IUserService userService) : ControllerBase
{
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetOrCreateUser(string userId, [FromQuery] string? name, [FromQuery] string? institution)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");
 
        var user = await userService.GetOrCreateUserAsync(userId, name ?? string.Empty, institution);
        return Ok(user);
    }
}
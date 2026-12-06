using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StudySyncAI.Interfaces.Services;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Controllers;

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("auth")]   // limits password guessing (see Program.cs)
public class AuthController(IAuthService authService) : ControllerBase
{
    // POST api/auth/register
    // Turns the current guest profile into an account, keeping its data
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestModel request)
    {
        try
        {
            return Ok(await authService.RegisterAsync(request));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestModel request)
    {
        try
        {
            return Ok(await authService.LoginAsync(request));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }
}

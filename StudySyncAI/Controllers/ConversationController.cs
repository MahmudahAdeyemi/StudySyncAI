using Microsoft.AspNetCore.Mvc;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Controllers;
[ApiController]
[Route("api/[controller]")]
public class ConversationController(IConversationService conversationService) : Controller
{
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetConversations(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");
 
        var conversations = await conversationService.GetRecentAsync(userId);
        return Ok(conversations);
    }
}
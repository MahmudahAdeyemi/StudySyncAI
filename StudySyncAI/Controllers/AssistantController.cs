using Microsoft.AspNetCore.Mvc;
using StudySyncAI.Interfaces.Services;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Controllers;
[ApiController]
[Route("api/[controller]")]
public class AssistantController(IAssistantService assistantService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] AssistantRequestModel request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest("UserId is required");

        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest("Message is required");

        var response = await assistantService.HandleMessage(request.UserId, request.Message, request.Name, request.Institution);

        return Ok(response);
    }
}
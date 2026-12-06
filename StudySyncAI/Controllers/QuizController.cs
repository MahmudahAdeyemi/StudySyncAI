using Microsoft.AspNetCore.Mvc;
using StudySyncAI.Interfaces.Services;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QuizController(IQuizService quizService) : ControllerBase
{
    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody] GenerateQuizRequestModel request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest("UserId is required");
 
        if (string.IsNullOrWhiteSpace(request.CourseName))
            return BadRequest("CourseName is required");
 
        // Enforce minimum of 10 questions (and a maximum of 50)
        var count = Math.Clamp(request.QuestionCount, 10, 50);
 
        try
        {
            var result = await quizService.GenerateQuizAsync(
                request.UserId,
                request.CourseName,
                request.Task ?? string.Empty,
                request.PlanDay ?? string.Empty,
                count);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    // GET api/quiz/{userId}/topics
    // Per-topic quiz performance across recent quizzes, weakest first.
    // Each item has isWeak = true when accuracy is below 60%.
    [HttpGet("{userId}/topics")]
    public async Task<IActionResult> GetTopicPerformance(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");

        var topics = await quizService.GetTopicPerformanceAsync(userId);
        return Ok(topics);
    }
 
    [HttpPost("submit")]
    public async Task<IActionResult> Submit([FromBody] SubmitQuizRequestModel request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest("UserId is required");
 
        if (request.Answers == null || request.Answers.Count == 0)
            return BadRequest("Answers are required");
 
        try
        {
            var result = await quizService.SubmitQuizAsync(
                request.UserId,
                request.QuizSessionId,
                request.Answers);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
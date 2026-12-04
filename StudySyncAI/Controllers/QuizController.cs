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
 
        // Enforce minimum of 10 questions
        var count = Math.Max(10, request.QuestionCount);
 
        var result = await quizService.GenerateQuizAsync(
            request.UserId,
            request.CourseName,
            request.Task,
            request.PlanDay,
            count);
 
        return Ok(result);
    }
 
    [HttpPost("submit")]
    public async Task<IActionResult> Submit([FromBody] SubmitQuizRequestModel request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest("UserId is required");
 
        if (request.Answers == null || request.Answers.Count == 0)
            return BadRequest("Answers are required");
 
        var result = await quizService.SubmitQuizAsync(
            request.UserId,
            request.QuizSessionId,
            request.Answers);
 
        return Ok(result);
    }
}
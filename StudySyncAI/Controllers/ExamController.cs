using Microsoft.AspNetCore.Mvc;
using StudySyncAI.Interfaces.Services;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Controllers;
[ApiController]
[Route("api/[controller]")]
public class ExamController(IExamService examService) : ControllerBase
{
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetExams(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");
 
        var exams = await examService.GetExamsByUserIdAsync(userId);
        return Ok(exams);
    }
 
    // POST api/exam
    // Manually save exams (e.g. from a form or bulk paste)
    [HttpPost]
    public async Task<IActionResult> SaveExams([FromBody] CreateExamsRequestModel request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest("UserId is required");
 
        if (request.Exams == null || request.Exams.Count == 0)
            return BadRequest("At least one exam is required");
 
        var saved = await examService.SaveExamsAsync(request.UserId, request.Exams);
        return Ok(saved);
    }
 
    // DELETE api/exam/{examId}?userId=xxx
    // Remove a specific exam
    [HttpDelete("{examId}")]
    public async Task<IActionResult> DeleteExam(int examId, [FromQuery] string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest("UserId is required");
 
        var deleted = await examService.DeleteExamAsync(examId, userId);
        if (!deleted) return NotFound("Exam not found or does not belong to this user");
 
        return Ok(new { message = "Exam deleted successfully" });
    }
}
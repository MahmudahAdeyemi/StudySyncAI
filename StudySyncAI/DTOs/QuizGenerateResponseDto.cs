namespace StudySyncAI.DTOs;

public class QuizGenerateResponseDto
{
    public int QuizSessionId { get; set; }
    public string CourseName { get; set; }
    public string PlanDay { get; set; }
    public List<QuizQuestionDto> Questions { get; set; }
}
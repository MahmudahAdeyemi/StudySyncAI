namespace StudySyncAI.DTOs;

public class QuizGenerateResponseDto
{
    public int QuizSessionId { get; set; }
    public string CourseName { get; set; }
    public string PlanDay { get; set; }

    // Questions WITHOUT the correct answers — answers are only revealed after submission
    public List<QuizQuestionPublicDto> Questions { get; set; } = new();
}

public class QuizQuestionPublicDto
{
    public int Index { get; set; }
    public string Question { get; set; } = string.Empty;
    public string? Topic { get; set; }
    public List<string> Options { get; set; } = new();
}

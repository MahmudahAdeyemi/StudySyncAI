namespace StudySyncAI.DTOs;

public class QuizSubmitResponseDto
{
    public int Score { get; set; }
    public int Total { get; set; }
    public bool Passed { get; set; }
    public string FeedbackMessage { get; set; }
    public List<QuizQuestionDto> Questions { get; set; } = new();

    // Per-topic score for this quiz (weakest first)
    public List<TopicResultDto> TopicResults { get; set; } = new();
}
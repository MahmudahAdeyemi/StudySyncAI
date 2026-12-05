namespace StudySyncAI.DTOs;

public class QuizQuestionDto
{
    public int Index { get; set; }
    public string Question { get; set; }
    public List<string> Options { get; set; }
    public int CorrectIndex { get; set; }

    // Short topic name from the course outline, e.g. "CPU scheduling"
    public string? Topic { get; set; }
}
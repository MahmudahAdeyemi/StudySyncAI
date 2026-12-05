namespace StudySyncAI.DTOs;

// How a student performed on one topic of one course, across quiz questions
public class TopicResultDto
{
    public string CourseName { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public int Correct { get; set; }
    public int Total { get; set; }
    public int AccuracyPercent { get; set; }
    public bool IsWeak { get; set; }
}

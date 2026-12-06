namespace StudySyncAI.DTOs;

public class ExamDto
{
    public int Id { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public DateTime ExamDate { get; set; }
    public int DaysUntilExam { get; set; }
    public bool HasOutline { get; set; }
}
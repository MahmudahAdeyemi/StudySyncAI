namespace StudySyncAI.RequestModels;

public class CreateExamRequestModel
{
    public string CourseName { get; set; } = string.Empty;
    public DateTime ExamDate { get; set; }
}
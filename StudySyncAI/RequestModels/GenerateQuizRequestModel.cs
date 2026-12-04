namespace StudySyncAI.RequestModels;

public class GenerateQuizRequestModel
{
    public string UserId { get; set; }
    public string CourseName { get; set; }
    public string Task { get; set; }
    public string PlanDay { get; set; }
    public int QuestionCount { get; set; } = 10;
}
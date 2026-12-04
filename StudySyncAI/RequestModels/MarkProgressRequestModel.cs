namespace StudySyncAI.RequestModels;

public class MarkProgressRequestModel
{
    public string UserId { get; set; }
    public string PlanDay { get; set; }
    public string CourseName { get; set; }
    public bool IsDone { get; set; }
}
namespace StudySyncAI.RequestModels;

public class AssistantRequestModel
{
    public string UserId { get; set; }
    public string Message { get; set; }
    public string Name { get; set; }
    public string? Institution { get; set; }
}
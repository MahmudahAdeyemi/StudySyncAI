namespace StudySyncAI.RequestModels;

public class CreateExamsRequestModel
{
    public string UserId { get; set; } = string.Empty;
    public List<CreateExamRequestModel> Exams { get; set; } = new();
}
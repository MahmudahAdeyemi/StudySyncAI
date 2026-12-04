namespace StudySyncAI.RequestModels;

public class SubmitQuizRequestModel
{
    
    public string UserId { get; set; }
    public int QuizSessionId { get; set; }
    public List<int> Answers { get; set; }
}
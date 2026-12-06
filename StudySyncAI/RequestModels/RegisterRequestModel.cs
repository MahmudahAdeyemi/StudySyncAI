namespace StudySyncAI.RequestModels;

public class RegisterRequestModel
{
    // The guest ID this browser has been using; its exams, plans and quizzes move into the account
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Institution { get; set; }
}

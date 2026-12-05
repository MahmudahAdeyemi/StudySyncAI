namespace StudySyncAI.Entities;

public class QuizSession
{
    public int Id { get; set; }
    public string UserId { get; set; }
 
    public string CourseName { get; set; }
    public string TaskDescription { get; set; }
    public string PlanDay { get; set; }
 
    // JSON array of QuizQuestion stored as string
    public string QuestionsJson { get; set; }

    // JSON array of the option index the student chose for each question (null until submitted)
    public string? AnswersJson { get; set; }
 
    public int? Score { get; set; }
    public int? TotalQuestions { get; set; }
    public bool Passed { get; set; } = false;
    public bool IsCompleted { get; set; } = false;
 
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
 
    public User User { get; set; }
}
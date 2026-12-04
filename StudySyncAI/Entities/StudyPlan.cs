namespace StudySyncAI.Entities;

public class StudyPlan
{
    public int Id { get; set; }
    public string UserId { get; set; }

    public string PlanText { get; set; }   
    public string PlanJson { get; set; }   

    public DateTime StartDate { get; set; }
    public int DurationInDays { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    
    public User User { get; set; }
}
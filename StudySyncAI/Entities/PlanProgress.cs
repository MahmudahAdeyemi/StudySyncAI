namespace StudySyncAI.Entities;

public class PlanProgress
{
    public int Id { get; set; }
    public string UserId { get; set; }
 
    // Identifies the plan row — we use a combo of day + course as a unique key
    public string PlanDay { get; set; }
    public string CourseName { get; set; }
 
    public bool IsDone { get; set; } = false;
    public DateTime MarkedAt { get; set; } = DateTime.UtcNow;
 
    public User User { get; set; }
}
namespace StudySyncAI.DTOs;

public class StudyPlanDto
{
    public int Id { get; set; }
    public string PlanText { get; set; } = string.Empty;
    public string PlanJson { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public int DurationInDays { get; set; }
    public DateTime CreatedAt { get; set; }
}
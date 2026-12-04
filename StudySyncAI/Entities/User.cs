namespace StudySyncAI.Entities;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Course> Courses { get; set; } = new();
    public List<Exam> Exams { get; set; } = new();
    public List<StudyPlan> StudyPlans { get; set; } = new();
    public List<Conversation> Conversations { get; set; } = new();
    public List<QuizSession> QuizSessions { get; set; } = new();
    public List<PlanProgress> PlanProgresses { get; set; } = new();
}
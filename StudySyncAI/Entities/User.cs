using System.ComponentModel.DataAnnotations.Schema;

namespace StudySyncAI.Entities;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; }

    // e.g. "University of Lagos". Optional; used to tailor plans and quizzes
    public string? Institution { get; set; }

    // Optional account. Guests have neither; registering sets both.
    public string? Email { get; set; }          // stored lower-case, unique
    public string? PasswordHash { get; set; }   // never the password itself

    [NotMapped]
    public bool IsRegistered => !string.IsNullOrEmpty(PasswordHash);
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Course> Courses { get; set; } = new();
    public List<Exam> Exams { get; set; } = new();
    public List<StudyPlan> StudyPlans { get; set; } = new();
    public List<Conversation> Conversations { get; set; } = new();
    public List<QuizSession> QuizSessions { get; set; } = new();
    public List<PlanProgress> PlanProgresses { get; set; } = new();
}
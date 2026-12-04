using Microsoft.EntityFrameworkCore;
using StudySyncAI.Entities;

namespace StudySyncAI.Data;

public class MyContext : DbContext
{
    public MyContext(DbContextOptions<MyContext> options)  : base(options) { }
    public DbSet<User>  Users { get; set; }
    public DbSet<Conversation> Conversations { get; set; }
    public DbSet<StudyPlan> StudyPlans { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<Exam> Exams { get; set; }
    public DbSet<QuizSession> QuizSessions { get; set; }
    public DbSet<PlanProgress> PlanProgresses { get; set; }
}
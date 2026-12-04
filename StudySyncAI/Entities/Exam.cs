namespace StudySyncAI.Entities;

public class Exam
{
    public int Id { get; set; }
    public string UserId { get; set; }
    public string? CourseOutline { get; set; }
    public string CourseName { get; set; }
    public DateTime ExamDate { get; set; }

    public User User { get; set; }
}
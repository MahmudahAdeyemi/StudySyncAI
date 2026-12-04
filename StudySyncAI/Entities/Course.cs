namespace StudySyncAI.Entities;

public class Course
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    public string Name { get; set; }
    public string CourseTitle { get; set; }
    
    public User User { get; set; }
}
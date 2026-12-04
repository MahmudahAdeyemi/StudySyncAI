namespace StudySyncAI.Entities;

public class Conversation
{
    public int Id { get; set; }
    public string UserId { get; set; }

    public string Role { get; set; }
    public string Message { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; }
}
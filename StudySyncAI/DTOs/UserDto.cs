namespace StudySyncAI.DTOs;

public class UserDto
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Institution { get; set; }
    public string? Email { get; set; }
    public bool IsRegistered { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsReturning { get; set; }
}
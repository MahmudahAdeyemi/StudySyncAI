namespace StudySyncAI.DTOs;

public class AuthResponseDto
{
    // Send as "Authorization: Bearer <token>" on every request for this account
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = new();
}

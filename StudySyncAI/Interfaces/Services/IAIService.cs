namespace StudySyncAI.Interfaces.Services;

public interface IAIService
{
    Task<string> GetResponse(string prompt);
}
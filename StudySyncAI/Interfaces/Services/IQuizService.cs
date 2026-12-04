using StudySyncAI.DTOs;

namespace StudySyncAI.Interfaces.Services;

public interface IQuizService
{
    Task<QuizGenerateResponseDto> GenerateQuizAsync(
        string userId, string courseName, string task, string planDay, int questionCount = 10);
    Task<QuizSubmitResponseDto> SubmitQuizAsync(string userId, int quizSessionId, List<int> answers);
}
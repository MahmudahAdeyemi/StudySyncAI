using StudySyncAI.DTOs;

namespace StudySyncAI.Interfaces.Services;

public interface IQuizService
{
    Task<QuizGenerateResponseDto> GenerateQuizAsync(
        string userId, string courseName, string task, string planDay, int questionCount = 10);
    Task<QuizSubmitResponseDto> SubmitQuizAsync(string userId, int quizSessionId, List<int> answers);

    // Topic-level performance across the student's recent quizzes, weakest first
    Task<List<TopicResultDto>> GetTopicPerformanceAsync(string userId);
}
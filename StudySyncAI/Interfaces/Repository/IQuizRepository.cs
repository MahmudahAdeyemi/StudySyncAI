using StudySyncAI.Entities;

namespace StudySyncAI.Interfaces.Repository;

public interface IQuizRepository
{
    Task<QuizSession> AddAsync(QuizSession session);
    Task<QuizSession?> GetByIdAsync(int id);
    Task UpdateAsync(QuizSession session);
    Task<List<QuizSession>> GetByUserIdAsync(string userId);
}
using StudySyncAI.Entities;

namespace StudySyncAI.Interfaces.Repository;

public interface IExamRepository
{
    Task AddRangeAsync(List<Exam> exams);
    Task<List<Exam>> GetByUserIdAsync(string userId);
    Task<bool> DeleteAsync(int examId, string userId);
    Task SaveOutlineAsync(string userId, string courseName, string outline);
}

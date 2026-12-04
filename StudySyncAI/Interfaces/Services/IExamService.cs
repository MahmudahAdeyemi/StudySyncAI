using StudySyncAI.DTOs;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Interfaces.Services;

public interface IExamService
{
    Task<List<ExamDto>> GetExamsByUserIdAsync(string userId);
    Task<List<ExamDto>> SaveExamsAsync(string userId, List<CreateExamRequestModel> exams);
    Task<bool> DeleteExamAsync(int examId, string userId);
}
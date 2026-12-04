using Microsoft.EntityFrameworkCore;
using StudySyncAI.Data;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Implementation.Repository;

public class ExamRepository(MyContext context) : IExamRepository
{
    public async Task AddRangeAsync(List<Exam> exams)
    {
        await context.Exams.AddRangeAsync(exams);
        await context.SaveChangesAsync();
    }

    public async Task<List<Exam>> GetByUserIdAsync(string userId)
    {
        return await context.Exams
            .Where(x => x.UserId == userId)
            .ToListAsync();
    }
    public async Task<bool> DeleteAsync(int examId, string userId)
    {
        var exam = await context.Exams
            .FirstOrDefaultAsync(x => x.Id == examId && x.UserId == userId);
 
        if (exam is null) return false;
 
        context.Exams.Remove(exam);
        await context.SaveChangesAsync();
        return true;
    }public async Task SaveOutlineAsync(string userId, string courseName, string outline)
    {
        var exam = await context.Exams
            .FirstOrDefaultAsync(x =>
                x.UserId == userId &&
                x.CourseName.ToUpper() == courseName.ToUpper());
 
        if (exam is null) return;
 
        exam.CourseOutline = outline;
        context.Exams.Update(exam);
        await context.SaveChangesAsync();
    }
}
using System.Globalization;
using System.Text.RegularExpressions;
using StudySyncAI.DTOs;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Implementation.Service;

public class ExamService(IExamRepository examRepository) : IExamService
{
    public async Task<List<ExamDto>> GetExamsByUserIdAsync(string userId)
    {
        var exams = await examRepository.GetByUserIdAsync(userId);
        return exams.Select(MapToDto).ToList();
    }
    public async Task<List<ExamDto>> SaveExamsAsync(string userId, List<CreateExamRequestModel> exams)
    {
        var entities = exams.Select(e => new Exam
        {
            UserId = userId,
            CourseName = e.CourseName.ToUpper().Trim(),
            // An exam date is a calendar date: keep the day as typed (ToUniversalTime shifted it back an hour → previous day)
            ExamDate = DateTime.SpecifyKind(e.ExamDate.Date, DateTimeKind.Utc)
        }).ToList();
 
        await examRepository.AddRangeAsync(entities);
        return entities.Select(MapToDto).ToList();
    }
    public async Task<bool> DeleteExamAsync(int examId, string userId)
    {
        return await examRepository.DeleteAsync(examId, userId);
    }
 
    // Called by AssistantService to auto-extract exams from user messages
    // e.g. "CSC101 on May 10" or "MTH102 - May 15"
    public static List<CreateExamRequestModel> ExtractExamsFromText(string text)
    {
        var results = new List<CreateExamRequestModel>();
        var currentYear = DateTime.UtcNow.Year;
 
        // Matches: CSC101 on May 10 | MTH102 - May 15, 2025 | ENG201 May 20
        var pattern = new Regex(
            @"([A-Z]{2,4}\s*\d{2,4})\s*(?:on|[-–])?\s*([A-Za-z]+\s+\d{1,2}(?:,?\s*\d{4})?)",
            RegexOptions.IgnoreCase
        );
 
        foreach (Match match in pattern.Matches(text))
        {
            var courseRaw = match.Groups[1].Value.Trim().ToUpper().Replace(" ", "");
            var dateRaw = match.Groups[2].Value.Trim();
 
            // Append current year if not included
            var yearWasGiven = Regex.IsMatch(dateRaw, @"\d{4}");
            if (!yearWasGiven)
                dateRaw += $", {currentYear}";
 
            if (DateTime.TryParse(dateRaw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            {
                // "CSC301 on Jan 15" typed in December means NEXT January, not one in the past
                if (!yearWasGiven && parsedDate.Date < DateTime.UtcNow.Date)
                    parsedDate = parsedDate.AddYears(1);

                results.Add(new CreateExamRequestModel()
                {
                    CourseName = courseRaw,
                    ExamDate = parsedDate
                });
            }
        }
 
        return results;
    }
    
    

    private static ExamDto MapToDto(Exam e)
    {
        var daysUntil = (int)(e.ExamDate.Date - DateTime.UtcNow.Date).TotalDays;
        return new ExamDto
        {
            Id = e.Id,
            CourseName = e.CourseName,
            ExamDate = e.ExamDate,
            DaysUntilExam = daysUntil,
            HasOutline = !string.IsNullOrWhiteSpace(e.CourseOutline)
        };
    }
}
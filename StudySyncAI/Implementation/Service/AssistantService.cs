using System.Text.RegularExpressions;
using StudySyncAI.DTOs;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class AssistantService(
    IAIService aiService,
    IStudyPlanRepository studyRepo,
    IConversationRepository convRepo,
    IExamRepository examRepo,
    IUserService userService,
    IExamService examService) : IAssistantService
{
    public async Task<AssistantResponseDto> HandleMessage(string userId, string message, string name)
    {
        // 1. Get or create user
        await userService.GetOrCreateUserAsync(userId, name);

        // 2. Save user message
        await convRepo.AddAsync(new Conversation
        {
            UserId = userId,
            Role = "user",
            Message = message
        });

        // 3. Auto-extract and save exams mentioned in the message
        var extractedExams = ExamService.ExtractExamsFromText(message);
        if (extractedExams.Count > 0)
        {
            var existing = await examRepo.GetByUserIdAsync(userId);
            var existingCourses = existing.Select(e => e.CourseName.ToUpper()).ToHashSet();
            var newExams = extractedExams
                .Where(e => !existingCourses.Contains(e.CourseName.ToUpper()))
                .ToList();
            if (newExams.Count > 0)
                await examService.SaveExamsAsync(userId, newExams);
        }

        // 4. Detect intent
        var intent = DetectIntent(message);

        // 5. Auto-save course outline if user is providing one
        //    Trigger: message is long (>80 chars) and contains outline-like keywords
        await TrySaveCourseOutline(userId, message);

        // 6. Get full context
        var exams = await examRepo.GetByUserIdAsync(userId);
        var previousPlan = await studyRepo.GetLatestByUserIdAsync(userId);
        var conversations = await convRepo.GetRecentByUserIdAsync(userId);

        // 7. Build prompt
        var prompt = BuildPrompt(message, intent, exams, previousPlan, conversations);

        // 8. Call AI
        var aiResponse = await aiService.GetResponse(prompt);

        // 9. Save AI response
        await convRepo.AddAsync(new Conversation
        {
            UserId = userId,
            Role = "assistant",
            Message = aiResponse
        });

        // 10. If plan was generated → save it
        if (intent == "planner" || intent == "modify")
        {
            var planJson = ExtractJson(aiResponse);
            if (!string.IsNullOrEmpty(planJson))
            {
                await studyRepo.AddAsync(new StudyPlan
                {
                    UserId = userId,
                    PlanText = aiResponse,
                    PlanJson = planJson,
                    StartDate = DateTime.UtcNow,
                    DurationInDays = 7
                });
            }
        }

        return new AssistantResponseDto { Message = aiResponse };
    }

    // ─── Try to detect and save a course outline from the user's message ───
    // Heuristic: long message that contains week/chapter/topic keywords
    // and we can match it to an existing course
    private async Task TrySaveCourseOutline(string userId, string message)
    {
        var isLong = message.Length > 80;
        var hasOutlineKeywords = Regex.IsMatch(message,
            @"\b(week|chapter|topic|lecture|unit|module|introduction|overview|definition)\b",
            RegexOptions.IgnoreCase);

        if (!isLong || !hasOutlineKeywords) return;

        var exams = await examRepo.GetByUserIdAsync(userId);
        if (!exams.Any()) return;

        // Try to find which course this outline belongs to
        // First line of message often has the course name
        var firstLine = message.Split('\n')[0].ToUpper();
        var matchedExam = exams.FirstOrDefault(e =>
            firstLine.Contains(e.CourseName.ToUpper()) ||
            message.ToUpper().StartsWith(e.CourseName.ToUpper()));

        // If no match on first line, check if there's only one exam — assume it's for that
        if (matchedExam == null && exams.Count == 1)
            matchedExam = exams[0];

        if (matchedExam != null)
            await examRepo.SaveOutlineAsync(userId, matchedExam.CourseName, message);
    }

    private string DetectIntent(string message)
    {
        var m = message.ToLower();

        if (m.Contains("modify") || m.Contains("adjust") || m.Contains("missed") || m.Contains("reschedule"))
            return "modify";

        if (m.Contains("plan") || m.Contains("study") || m.Contains("schedule"))
            return "planner";

        if (m.Contains("timetable") || m.Contains("exam"))
            return "exam";

        return "chat";
    }

    private string BuildPrompt(
        string message,
        string intent,
        List<Exam> exams,
        StudyPlan? previousPlan,
        List<Conversation> conversations)
    {
        var examText = exams.Any()
            ? string.Join("\n", exams.Select(e =>
                $"{e.CourseName} - {e.ExamDate:yyyy-MM-dd} ({(e.ExamDate.Date - DateTime.UtcNow.Date).Days} days away)" +
                (string.IsNullOrWhiteSpace(e.CourseOutline) ? " [no outline yet]" : " [outline provided ✓]")))
            : "No exams recorded yet.";

        // Include outlines in context for plan generation
        var outlinesText = exams
            .Where(e => !string.IsNullOrWhiteSpace(e.CourseOutline))
            .Select(e => $"--- {e.CourseName} Outline ---\n{e.CourseOutline}")
            .ToList();
        var outlineSection = outlinesText.Any()
            ? "\nCourse Outlines:\n" + string.Join("\n\n", outlinesText)
            : string.Empty;

        var convoText = string.Join("\n", conversations
            .OrderBy(c => c.CreatedAt)
            .TakeLast(20)
            .Select(c => $"{c.Role}: {c.Message}"));

        var modifyInstruction = intent == "modify"
            ? "The user has missed sessions or wants to adjust their plan. Reschedule missed tasks intelligently across remaining days."
            : string.Empty;

        // Check if any exam is missing an outline
        var missingOutlines = exams.Where(e => string.IsNullOrWhiteSpace(e.CourseOutline)).ToList();
        var outlinePromptInstruction = missingOutlines.Any() && (intent == "planner" || intent == "exam")
            ? $@"IMPORTANT: Before generating the study plan, ask the student to share their course outline/syllabus for: {string.Join(", ", missingOutlines.Select(e => e.CourseName))}. 
Tell them to paste the topics or weekly breakdown so you can create a more targeted plan and better quiz questions.
Only generate the plan if they have already provided outlines OR if they explicitly say to proceed without one."
            : string.Empty;

        return $@"
You are an intelligent academic assistant for UNILAG students.

Conversation History:
{convoText}

User Message:
{message}

Exam Timetable:
{examText}
{outlineSection}

Previous Study Plan:
{previousPlan?.PlanText ?? "No previous plan."}

Instructions:
- Be conversational, encouraging and smart
- If the user provides exam info, confirm and ask smart follow-up questions (hours per day, hardest subject)
- {outlinePromptInstruction}
- If you have enough info (exams + outline if available), generate a realistic daily study plan
- Prioritize courses with closer exam dates
- Use the course outline to make tasks specific and targeted, not generic
- {modifyInstruction}

IMPORTANT — When generating a study plan, ALWAYS return your response in TWO parts:

1. A short, friendly human-readable explanation
2. A JSON block in EXACTLY this format (no extra fields):

{{
  ""plan"": [
    {{
      ""day"": ""Monday, May 6"",
      ""course"": ""CSC101"",
      ""task"": ""Read Chapters 1-3, attempt past questions"",
      ""duration"": ""2 hours""
    }}
  ]
}}
";
    }

    private string ExtractJson(string aiResponse)
    {
        var start = aiResponse.IndexOf("{");
        var end = aiResponse.LastIndexOf("}");
        if (start >= 0 && end > start)
            return aiResponse.Substring(start, end - start + 1);
        return string.Empty;
    }
}
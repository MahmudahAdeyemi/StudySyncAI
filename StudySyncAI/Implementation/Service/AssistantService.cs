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
    IExamService examService,
    IQuizService quizService) : IAssistantService
{
    public async Task<AssistantResponseDto> HandleMessage(string userId, string message, string name, string? institution = null)
    {
        // 1. Get or create user
        var user = await userService.GetOrCreateUserAsync(userId, name, institution);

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
        var weakTopics = (await quizService.GetTopicPerformanceAsync(userId))
            .Where(t => t.IsWeak)
            .ToList();

        // 7. Build prompt
        var prompt = BuildPrompt(message, intent, exams, previousPlan, conversations, weakTopics, user.Institution);

        // 8. Call AI
        var aiResponse = await aiService.GetResponse(prompt);

        // 9. Save AI response
        await convRepo.AddAsync(new Conversation
        {
            UserId = userId,
            Role = "assistant",
            Message = aiResponse
        });

        // 10. If the reply contains a valid {"plan": [...]} block → save it.
        //     (Checked on every reply, not just "planner" intent: the AI may produce a plan
        //      after a follow-up like "yes" or "okay", which no keyword would catch.)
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

        // The outline must name its course on the first line, e.g. "CSC 305 outline:".
        // Course codes are stored without spaces ("CSC305"), so compare without spaces.
        // (Previously, with only one exam, ANY long message was saved as its outline,
        //  overwriting the real one.)
        static string Normalise(string s) => Regex.Replace(s, @"\s+", "").ToUpper();
        var firstLine = Normalise(message.Split('\n')[0]);

        var matchedExam = exams.FirstOrDefault(e => firstLine.Contains(Normalise(e.CourseName)));

        if (matchedExam != null)
            await examRepo.SaveOutlineAsync(userId, matchedExam.CourseName, message);
    }

    private string DetectIntent(string message)
    {
        var m = message.ToLower();

        // Whole-word matching so e.g. "explanation" or "planet" don't count as "plan",
        // and a question like "how do I study recursion?" isn't treated as a plan request.
        bool Has(string pattern) => Regex.IsMatch(m, pattern);

        if (Has(@"\b(missed|reschedule|adjust|modify|rearrange|fell behind|behind schedule)\b"))
            return "modify";

        if (Has(@"\b(study plan|plan|timetable for me|schedule|generate|proceed|go ahead)\b"))
            return "planner";

        if (Has(@"\b(timetable|exams?)\b"))
            return "exam";

        return "chat";
    }

    private string BuildPrompt(
        string message,
        string intent,
        List<Exam> exams,
        StudyPlan? previousPlan,
        List<Conversation> conversations,
        List<TopicResultDto> weakTopics,
        string? institution)
    {
        var studentDescription = string.IsNullOrWhiteSpace(institution)
            ? "university students"
            : $"students at {institution}";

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

        // Quiz results feed back into planning: Assess → Adapt
        var weakTopicsText = weakTopics.Any()
            ? string.Join("\n", weakTopics.Select(t =>
                $"{t.CourseName} – {t.Topic}: {t.Correct}/{t.Total} correct ({t.AccuracyPercent}%)"))
            : "No weak topics identified from quizzes yet.";

        // Check if any exam is missing an outline
        var missingOutlines = exams.Where(e => string.IsNullOrWhiteSpace(e.CourseOutline)).ToList();
        var outlinePromptInstruction = missingOutlines.Any() && (intent == "planner" || intent == "exam")
            ? $@"IMPORTANT: Before generating the study plan, ask the student to share their course outline/syllabus for: {string.Join(", ", missingOutlines.Select(e => e.CourseName))}. 
Tell them to paste the topics or weekly breakdown, starting with the course code on the first line (e.g. ""CSC 305 outline:""), so you can create a more targeted plan and better quiz questions.
Only generate the plan if they have already provided outlines OR if they explicitly say to proceed without one."
            : string.Empty;

        return $@"
You are an intelligent academic assistant for {studentDescription}.

Today's date: {DateTime.UtcNow:dddd, d MMMM yyyy}

Conversation History:
{convoText}

User Message:
{message}

Exam Timetable:
{examText}
{outlineSection}

Previous Study Plan:
{previousPlan?.PlanJson ?? "No previous plan."}

Weak Topics (from the student's recent quiz results):
{weakTopicsText}

Instructions:
- Be conversational, encouraging and smart
- If the user provides exam info, confirm and ask smart follow-up questions (hours per day, hardest subject)
- {outlinePromptInstruction}
- If you have enough info (exams + outline if available), generate a realistic daily study plan
- Prioritize courses with closer exam dates
- Use the course outline to make tasks specific and targeted, not generic
- Every task MUST name concrete topics (e.g. ""Round Robin and SJF scheduling: work 5 examples""), never vague tasks like ""overview of core concepts"" or ""foundational readings""
- If you don't know what a course covers (no outline and you can't tell from the conversation), ask the student for the course title or outline instead of inventing vague tasks
- When weak topics are listed above, schedule extra revision sessions for them, name them in the task, and mention briefly why they were added
- {modifyInstruction}

IMPORTANT — Only include the JSON block when you are giving the student their actual study plan.
Do NOT include JSON for samples, previews, drafts, or while you are still asking questions.
When generating a study plan, ALWAYS return your response in TWO parts:

1. A short, friendly human-readable explanation
2. A JSON block in EXACTLY this format (no extra fields):

{{
  ""plan"": [
    {{
      ""day"": ""Monday, May 6"",
      ""course"": ""CSC101"",
      ""task"": ""Linked lists: insertion and deletion, solve 5 past questions"",
      ""duration"": ""2 hours""
    }}
  ]
}}
";
    }

    // Finds the {"plan": [...]} block in the AI reply and checks it is valid JSON.
    // (Previously it took everything from the first "{" to the last "}", which breaks
    //  when the explanation text itself contains braces.)
    private string ExtractJson(string aiResponse)
    {
        var planKey = aiResponse.IndexOf("\"plan\"", StringComparison.OrdinalIgnoreCase);
        if (planKey < 0) return string.Empty;

        var start = aiResponse.LastIndexOf('{', planKey);
        if (start < 0) return string.Empty;

        // Walk forward to the matching closing brace
        var depth = 0;
        var inString = false;
        for (var i = start; i < aiResponse.Length; i++)
        {
            var c = aiResponse[i];
            if (c == '"' && aiResponse[i - 1] != '\\') inString = !inString;
            if (inString) continue;
            if (c == '{') depth++;
            else if (c == '}' && --depth == 0)
            {
                var candidate = aiResponse.Substring(start, i - start + 1);
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(candidate);
                    return doc.RootElement.TryGetProperty("plan", out var plan)
                           && plan.ValueKind == System.Text.Json.JsonValueKind.Array
                        ? candidate
                        : string.Empty;
                }
                catch (System.Text.Json.JsonException)
                {
                    return string.Empty;
                }
            }
        }
        return string.Empty;
    }
}

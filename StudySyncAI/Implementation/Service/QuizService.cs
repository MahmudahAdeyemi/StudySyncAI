using System.Text.Json;
using StudySyncAI.DTOs;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class QuizService(
    IAIService aiService,
    IQuizRepository quizRepo,
    IPlanProgressRepository progressRepo,
    IExamRepository examRepo,
    IUserRepository userRepo) : IQuizService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    // A topic counts as weak below this accuracy (same bar as passing a quiz)
    private const double WeakTopicThreshold = 0.6;

    // Only recent quizzes count, so topics the student has since improved on stop showing as weak
    private const int RecentQuizzesForWeakTopics = 10;

    private const string GeneralTopic = "General";

    public async Task<QuizGenerateResponseDto> GenerateQuizAsync(
        string userId, string courseName, string task, string planDay, int questionCount = 10)
    {
        var user = await userRepo.GetUserAsync(userId)
            ?? throw new KeyNotFoundException("User not found");

        var student = string.IsNullOrWhiteSpace(user.Institution)
            ? "a university student"
            : $"a student at {user.Institution}";
        var curriculum = string.IsNullOrWhiteSpace(user.Institution)
            ? "a typical university curriculum"
            : $"the curriculum at {user.Institution}";

        // Enforce minimum of 10 and a sensible maximum (very long quizzes time out)
        questionCount = Math.Clamp(questionCount, 10, 50);

        // Fetch course outline if stored for richer questions
        var exams = await examRepo.GetByUserIdAsync(userId);
        var exam = exams.FirstOrDefault(e => e.CourseName.ToUpper() == courseName.ToUpper());
        var hasOutline = !string.IsNullOrWhiteSpace(exam?.CourseOutline);

        var outlineContext = hasOutline
            ? $"\n\nCourse outline provided by the student:\n{exam!.CourseOutline}"
            : $"\n\nNo course outline was provided. Use the study task and what this course code " +
              $"usually covers in {curriculum}.";

        var topicRule = hasOutline
            ? "- \"topic\" must be one of the topics in the course outline, written exactly as it appears there (short form, e.g. \"CPU scheduling algorithms\")"
            : "- \"topic\" must be a short name of the subject-matter topic the question tests (2-5 words, e.g. \"Binary search trees\")";

        var prompt = $@"
You are an academic quiz generator for {student}.

Generate exactly {questionCount} multiple-choice questions to test understanding of this study session:

Course: {courseName}
Study task: {task}{outlineContext}

Rules:
- Test the SUBJECT MATTER of the course: definitions, how things work, worked examples, calculations, comparisons
- NEVER ask about studying itself, syllabi, readings, course structure, or what an ""overview"" or ""introduction"" is
- If the study task is vague (e.g. ""overview of core concepts""), test the core concepts of the course itself
- Each question must have exactly 4 options (A, B, C, D) with exactly one correct answer
- Spread difficulty: about one third easy, one third medium, one third hard
- Cover several different topics where possible, not just one
{topicRule}
- correctIndex is 0-based (0=A, 1=B, 2=C, 3=D)
- Return ONLY raw JSON — no markdown, no explanation, no text outside the JSON

Exact format:
{{
  ""questions"": [
    {{
      ""index"": 0,
      ""topic"": ""Topic name"",
      ""question"": ""Question text here?"",
      ""options"": [""Option A"", ""Option B"", ""Option C"", ""Option D""],
      ""correctIndex"": 0
    }}
  ]
}}";

        var aiResponse = await aiService.GetResponse(prompt);

        var parsed = JsonSerializer.Deserialize<QuizGenerateRaw>(ExtractJsonObject(aiResponse), JsonOpts)
            ?? throw new Exception("Failed to parse quiz JSON from AI");

        // Drop malformed questions (wrong number of options, invalid answer index)
        var validQuestions = parsed.Questions
            .Where(q => !string.IsNullOrWhiteSpace(q.Question)
                        && q.Options is { Count: 4 }
                        && q.CorrectIndex is >= 0 and <= 3)
            .ToList();

        if (validQuestions.Count == 0)
            throw new Exception("AI returned no valid quiz questions");

        for (var i = 0; i < validQuestions.Count; i++)
        {
            // Re-number so indexes always match positions
            validQuestions[i].Index = i;
            validQuestions[i].Topic = NormaliseTopic(validQuestions[i].Topic);
        }

        var session = await quizRepo.AddAsync(new QuizSession
        {
            UserId = userId,
            CourseName = courseName,
            TaskDescription = task,
            PlanDay = planDay,
            QuestionsJson = JsonSerializer.Serialize(validQuestions),
            IsCompleted = false
        });

        return new QuizGenerateResponseDto
        {
            QuizSessionId = session.Id,
            CourseName = courseName,
            PlanDay = planDay,
            // Never send CorrectIndex to the browser before submission
            Questions = validQuestions.Select(q => new QuizQuestionPublicDto
            {
                Index = q.Index,
                Topic = q.Topic,
                Question = q.Question,
                Options = q.Options
            }).ToList()
        };
    }

    public async Task<QuizSubmitResponseDto> SubmitQuizAsync(
        string userId, int quizSessionId, List<int> answers)
    {
        var session = await quizRepo.GetByIdAsync(quizSessionId);

        // Treat "belongs to someone else" the same as "not found" so IDs can't be probed
        if (session is null || session.UserId != userId)
            throw new KeyNotFoundException("Quiz session not found");

        if (session.IsCompleted)
            throw new InvalidOperationException("This quiz has already been submitted. Generate a new quiz to try again.");

        var questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(session.QuestionsJson, JsonOpts)
            ?? throw new Exception("Could not read quiz questions");

        if (answers.Count != questions.Count)
            throw new ArgumentException($"Expected {questions.Count} answers but received {answers.Count}.");

        var score = questions.Where((q, i) => answers[i] == q.CorrectIndex).Count();
        var total = questions.Count;
        var passed = score >= (int)Math.Ceiling(total * 0.6);

        session.Score = score;
        session.TotalQuestions = total;
        session.Passed = passed;
        session.IsCompleted = true;
        session.AnswersJson = JsonSerializer.Serialize(answers);
        await quizRepo.UpdateAsync(session);

        if (passed)
            await progressRepo.UpsertAsync(userId, session.PlanDay, session.CourseName, true);

        var topicResults = ScoreByTopic(new[] { (session.CourseName, questions, answers) });
        var weakTopics = topicResults.Where(t => t.IsWeak).Select(t => t.Topic).ToList();

        var feedback = passed
            ? $"Great job! You scored {score}/{total}. This session is marked as ✅ complete!"
            : $"You scored {score}/{total}. You need 60% to pass. Review the material and try again!";

        if (weakTopics.Count > 0)
            feedback += $" Topics to revise: {string.Join(", ", weakTopics)}.";

        return new QuizSubmitResponseDto
        {
            Score = score,
            Total = total,
            Passed = passed,
            FeedbackMessage = feedback,
            Questions = questions,
            TopicResults = topicResults
        };
    }

    public async Task<List<TopicResultDto>> GetTopicPerformanceAsync(string userId)
    {
        var sessions = (await quizRepo.GetByUserIdAsync(userId))   // newest first
            .Where(s => s.IsCompleted && !string.IsNullOrWhiteSpace(s.AnswersJson))
            .Take(RecentQuizzesForWeakTopics)
            .ToList();

        var attempts = new List<(string Course, List<QuizQuestionDto> Questions, List<int> Answers)>();
        foreach (var s in sessions)
        {
            try
            {
                var questions = JsonSerializer.Deserialize<List<QuizQuestionDto>>(s.QuestionsJson, JsonOpts);
                var answers = JsonSerializer.Deserialize<List<int>>(s.AnswersJson!, JsonOpts);
                if (questions is not null && answers is not null)
                    attempts.Add((s.CourseName, questions, answers));
            }
            catch (JsonException)
            {
                // Skip a corrupted record rather than failing the whole request
            }
        }

        return ScoreByTopic(attempts);
    }

    // Groups questions by (course, topic) and works out accuracy for each. Weakest first.
    private static List<TopicResultDto> ScoreByTopic(
        IEnumerable<(string Course, List<QuizQuestionDto> Questions, List<int> Answers)> attempts)
    {
        var rows = attempts.SelectMany(a => a.Questions.Select((q, i) => new
        {
            Course = a.Course.ToUpper(),
            Topic = NormaliseTopic(q.Topic),
            IsCorrect = i < a.Answers.Count && a.Answers[i] == q.CorrectIndex
        }));

        return rows
            .GroupBy(r => (r.Course, Key: r.Topic.ToLowerInvariant()))
            .Select(g =>
            {
                var total = g.Count();
                var correct = g.Count(r => r.IsCorrect);
                var accuracy = (double)correct / total;
                return new TopicResultDto
                {
                    CourseName = g.Key.Course,
                    Topic = g.First().Topic,
                    Correct = correct,
                    Total = total,
                    AccuracyPercent = (int)Math.Round(accuracy * 100),
                    IsWeak = accuracy < WeakTopicThreshold
                };
            })
            .OrderBy(t => t.AccuracyPercent)
            .ThenByDescending(t => t.Total)
            .ToList();
    }

    private static string NormaliseTopic(string? topic)
    {
        var t = (topic ?? string.Empty).Trim();
        if (t.Length == 0) return GeneralTopic;
        return t.Length > 80 ? t[..80] : t;
    }

    // Gemini sometimes wraps JSON in ```json fences or adds text around it
    private static string ExtractJsonObject(string aiResponse)
    {
        var clean = aiResponse.Trim();
        var start = clean.IndexOf('{');
        var end = clean.LastIndexOf('}');
        return start >= 0 && end > start ? clean.Substring(start, end - start + 1) : clean;
    }

    private class QuizGenerateRaw
    {
        public List<QuizQuestionDto> Questions { get; set; } = new();
    }
}

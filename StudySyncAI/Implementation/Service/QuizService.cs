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
    IExamRepository examRepo) : IQuizService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<QuizGenerateResponseDto> GenerateQuizAsync(
        string userId, string courseName, string task, string planDay, int questionCount = 10)
    {
        // Enforce minimum of 10 and a sensible maximum (very long quizzes time out)
        questionCount = Math.Clamp(questionCount, 10, 50);

        // Fetch course outline if stored for richer questions
        var exams = await examRepo.GetByUserIdAsync(userId);
        var exam = exams.FirstOrDefault(e => e.CourseName.ToUpper() == courseName.ToUpper());
        var outlineContext = !string.IsNullOrWhiteSpace(exam?.CourseOutline)
            ? $"\n\nCourse Outline provided by student:\n{exam.CourseOutline}"
            : string.Empty;

        var prompt = $@"
You are an academic quiz generator for a Nigerian university student.

Generate exactly {questionCount} multiple-choice questions to test understanding of this study session:

Course: {courseName}
Task: {task}{outlineContext}

Rules:
- Each question must have exactly 4 options (A, B, C, D)
- Questions must be directly based on the task topic and course outline if provided
- Spread difficulty evenly: easy, medium, hard
- correctIndex is 0-based (0=A, 1=B, 2=C, 3=D)
- Return ONLY raw JSON — no markdown, no explanation, no text outside the JSON block

Exact format:
{{
  ""questions"": [
    {{
      ""index"": 0,
      ""question"": ""Question text here?"",
      ""options"": [""Option A"", ""Option B"", ""Option C"", ""Option D""],
      ""correctIndex"": 0
    }}
  ]
}}";

        var aiResponse = await aiService.GetResponse(prompt);

        // Strip markdown fences if Gemini wraps it
        var clean = aiResponse.Trim();
        if (clean.StartsWith("```"))
        {
            var lines = clean.Split('\n').ToList();
            lines.RemoveAt(0);
            if (lines.Count > 0 && lines.Last().TrimStart().StartsWith("```"))
                lines.RemoveAt(lines.Count - 1);
            clean = string.Join("\n", lines).Trim();
        }

        // Robustly extract JSON block
        var jsonStart = clean.IndexOf("{");
        var jsonEnd = clean.LastIndexOf("}");
        if (jsonStart >= 0 && jsonEnd > jsonStart)
            clean = clean.Substring(jsonStart, jsonEnd - jsonStart + 1);

        var parsed = JsonSerializer.Deserialize<QuizGenerateRaw>(clean, JsonOpts)
            ?? throw new Exception("Failed to parse quiz JSON from AI");

        // Drop malformed questions (wrong number of options, invalid answer index)
        var validQuestions = parsed.Questions
            .Where(q => !string.IsNullOrWhiteSpace(q.Question)
                        && q.Options is { Count: 4 }
                        && q.CorrectIndex is >= 0 and <= 3)
            .ToList();

        if (validQuestions.Count == 0)
            throw new Exception("AI returned no valid quiz questions");

        // Re-number so indexes always match positions
        for (var i = 0; i < validQuestions.Count; i++)
            validQuestions[i].Index = i;

        parsed.Questions = validQuestions;

        var session = await quizRepo.AddAsync(new QuizSession
        {
            UserId = userId,
            CourseName = courseName,
            TaskDescription = task,
            PlanDay = planDay,
            QuestionsJson = JsonSerializer.Serialize(parsed.Questions),
            IsCompleted = false
        });

        return new QuizGenerateResponseDto
        {
            QuizSessionId = session.Id,
            CourseName = courseName,
            PlanDay = planDay,
            // Never send CorrectIndex to the browser before submission
            Questions = parsed.Questions.Select(q => new QuizQuestionPublicDto
            {
                Index = q.Index,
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

        var score = 0;
        for (var i = 0; i < questions.Count; i++)
        {
            if (i < answers.Count && answers[i] == questions[i].CorrectIndex)
                score++;
        }

        var total = questions.Count;
        var passed = score >= (int)Math.Ceiling(total * 0.6);

        session.Score = score;
        session.TotalQuestions = total;
        session.Passed = passed;
        session.IsCompleted = true;
        await quizRepo.UpdateAsync(session);

        if (passed)
            await progressRepo.UpsertAsync(userId, session.PlanDay, session.CourseName, true);

        var feedback = passed
            ? $"Great job! You scored {score}/{total}. This session is marked as ✅ complete!"
            : $"You scored {score}/{total}. You need 60% to pass. Review the material and try again!";

        return new QuizSubmitResponseDto
        {
            Score = score,
            Total = total,
            Passed = passed,
            FeedbackMessage = feedback,
            Questions = questions
        };
    }

    private class QuizGenerateRaw
    {
        public List<QuizQuestionDto> Questions { get; set; } = new();
    }
}
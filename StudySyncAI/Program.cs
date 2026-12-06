using Microsoft.EntityFrameworkCore;
using StudySyncAI.Data;
using StudySyncAI.Implementation.Repository;
using StudySyncAI.Implementation.Service;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── CORS ───
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddScoped<IStudyPlanRepository, StudyPlanRepository>();
builder.Services.AddScoped<IConversationRepository, ConversationRepository>();
builder.Services.AddScoped<IExamRepository, ExamRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IQuizRepository, QuizRepository>();
builder.Services.AddScoped<IPlanProgressRepository, PlanProgressRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAssistantService, AssistantService>();
builder.Services.AddScoped<IConversationService, ConversationService>();
builder.Services.AddScoped<IExamService, ExamService>();
builder.Services.AddScoped<IStudyPlanService, StudyPlanService>();
builder.Services.AddScoped<IQuizService, QuizService>();
builder.Services.AddScoped<IPlanProgressService, PlanProgressService>();
// ─── AI provider ───
// Choose with "AI:Provider" in appsettings.json: "Claude" or "Gemini"
var aiProvider = builder.Configuration["AI:Provider"] ?? "Gemini";
var aiTimeout = TimeSpan.FromSeconds(120);   // long quizzes can take a while to generate

if (aiProvider.Equals("Claude", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddHttpClient<IAIService, ClaudeService>(c => c.Timeout = aiTimeout);
else
    builder.Services.AddHttpClient<IAIService, GeminiService>(c => c.Timeout = aiTimeout);

// ─── Database ───
builder.Services.AddDbContext<MyContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.Logger.LogInformation("AI provider: {Provider}", aiProvider);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ─── Middleware order matters ───
app.UseCors("AllowFrontend");       // CORS must be before everything else
app.UseHttpsRedirection();
app.UseDefaultFiles();   // serves wwwroot/index.html at http://localhost:5073/
app.UseStaticFiles();
app.UseAuthorization();
app.MapControllers();

app.Run();
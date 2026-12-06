using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StudySyncAI.Filters;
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
builder.Services.AddScoped<IAuthService, AuthService>();

// ─── Optional accounts (JWT) ───
// Fails at startup with instructions if Jwt:Key isn't set, rather than at first login
var signingKey = AuthService.GetSigningKey(builder.Configuration);
var jwtIssuer = AuthService.GetIssuer(builder.Configuration);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;   // keep "sub" as "sub"
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtIssuer,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

// At most 10 login/register attempts per minute from one IP address
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
});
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

// UserAccessFilter: registered accounts can only be accessed with their own login token
builder.Services.AddControllers(options => options.Filters.Add<UserAccessFilter>());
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
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
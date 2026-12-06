using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using StudySyncAI.DTOs;
using StudySyncAI.Entities;
using StudySyncAI.Interfaces.Repository;
using StudySyncAI.Interfaces.Services;
using StudySyncAI.RequestModels;

namespace StudySyncAI.Implementation.Service;

// Optional accounts. A guest registers to turn their current guest profile into an account
// (keeping all their data), then logs in with email + password on any device.
public class AuthService(IUserRepository userRepo, IConfiguration config) : IAuthService
{
    public const string UserIdClaim = "sub";
    private const int MinPasswordLength = 8;

    private static readonly Regex EmailPattern =
        new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly PasswordHasher<User> _hasher = new();

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestModel request)
    {
        var email = NormaliseEmail(request.Email);

        if (!EmailPattern.IsMatch(email))
            throw new ArgumentException("Please enter a valid email address.");

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length < MinPasswordLength)
            throw new ArgumentException($"Password must be at least {MinPasswordLength} characters.");

        if (string.IsNullOrWhiteSpace(request.UserId))
            throw new ArgumentException("UserId is required.");

        if (await userRepo.GetUserByEmailAsync(email) is not null)
            throw new InvalidOperationException("An account with this email already exists. Please log in.");

        var user = await userRepo.GetUserAsync(request.UserId);

        if (user is { IsRegistered: true })
            throw new InvalidOperationException("This profile already has an account. Please log in.");

        var isNew = user is null;
        user ??= new User { Id = request.UserId, Name = "Anonymous", CreatedAt = DateTime.UtcNow };

        if (!string.IsNullOrWhiteSpace(request.Name)) user.Name = request.Name.Trim();
        if (!string.IsNullOrWhiteSpace(request.Institution)) user.Institution = request.Institution.Trim();
        user.Email = email;
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        if (isNew) await userRepo.AddUserAsync(user);
        else await userRepo.UpdateUserAsync(user);

        return CreateResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestModel request)
    {
        var user = await userRepo.GetUserByEmailAsync(NormaliseEmail(request.Email));

        // Same message for "no such email" and "wrong password", so emails can't be probed
        const string failure = "Email or password is incorrect.";
        if (user?.PasswordHash is null || string.IsNullOrEmpty(request.Password))
            throw new UnauthorizedAccessException(failure);

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException(failure);

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(user, request.Password);
            await userRepo.UpdateUserAsync(user);
        }

        return CreateResponse(user);
    }

    private AuthResponseDto CreateResponse(User user)
    {
        var expiresAt = DateTime.UtcNow.AddDays(
            int.TryParse(config["Jwt:ExpiryDays"], out var days) ? days : 7);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[] { new Claim(UserIdClaim, user.Id) }),
            Issuer = GetIssuer(config),
            Audience = GetIssuer(config),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(GetSigningKey(config), SecurityAlgorithms.HmacSha256)
        };

        return new AuthResponseDto
        {
            Token = new JsonWebTokenHandler().CreateToken(descriptor),
            ExpiresAt = expiresAt,
            User = new UserDto
            {
                UserId = user.Id,
                Name = user.Name,
                Institution = user.Institution,
                Email = user.Email,
                IsRegistered = true,
                CreatedAt = user.CreatedAt,
                IsReturning = true
            }
        };
    }

    // Shared with Program.cs so tokens are signed and checked with the same key
    public static SymmetricSecurityKey GetSigningKey(IConfiguration config)
    {
        var key = config["Jwt:Key"];
        if (string.IsNullOrEmpty(key) || key.Length < 32)
            throw new InvalidOperationException(
                "Jwt:Key is missing or shorter than 32 characters. Set one with: " +
                "dotnet user-secrets set \"Jwt:Key\" \"$(openssl rand -base64 48)\" --project StudySyncAI");

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }

    public static string GetIssuer(IConfiguration config) => config["Jwt:Issuer"] ?? "StudySyncAI";

    private static string NormaliseEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}

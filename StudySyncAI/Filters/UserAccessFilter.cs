using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using StudySyncAI.Implementation.Service;
using StudySyncAI.Interfaces.Repository;

namespace StudySyncAI.Filters;

// Runs before every controller action.
// Finds the userId the request is about (route, query, or a request body's UserId):
//   - guest profile (no account) → allowed, as before
//   - registered account         → only allowed with a valid login token for that same account
// One rule in one place, so a new endpoint can't forget the check.
public class UserAccessFilter(IUserRepository userRepo) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var userId = FindUserId(context.ActionArguments);
        if (string.IsNullOrWhiteSpace(userId))
        {
            await next();
            return;
        }

        var user = await userRepo.GetUserAsync(userId);
        if (user is null || !user.IsRegistered)
        {
            await next();
            return;
        }

        var tokenUserId = context.HttpContext.User.FindFirst(AuthService.UserIdClaim)?.Value;
        if (tokenUserId == userId)
        {
            await next();
            return;
        }

        context.Result = new ObjectResult(new { message = "Please log in to access this account." })
        {
            StatusCode = StatusCodes.Status401Unauthorized
        };
    }

    private static string? FindUserId(IDictionary<string, object?> arguments)
    {
        if (arguments.TryGetValue("userId", out var value) && value is string id)
            return id;

        foreach (var argument in arguments.Values)
        {
            var property = argument?.GetType().GetProperty("UserId");
            if (property?.PropertyType == typeof(string))
                return property.GetValue(argument) as string;
        }

        return null;
    }
}

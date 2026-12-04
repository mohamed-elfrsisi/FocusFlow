namespace FocusFlow.PL.Middleware;

using System.Security.Claims;
using FocusFlow.DAL.UnitOfWork.Abstraction;
using Microsoft.IdentityModel.JsonWebTokens;

public class UserAccessMiddleware
{
    private static readonly TimeSpan ActivityWriteInterval = TimeSpan.FromMinutes(1);

    private readonly RequestDelegate _next;
    private readonly ILogger<UserAccessMiddleware> Logger;

    public UserAccessMiddleware(RequestDelegate next, ILogger<UserAccessMiddleware> logger)
    {
        _next = next;
        Logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IUnitOfWork uow, IClock clock)
    {
        if (string.Equals(context.Request.Path.Value, "/api/auth/logout", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        if (!TryGetUserId(context.User, out var userId))
        {
            await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, "unauthorized", "Authentication is required.");
            return;
        }

        var user = await uow.Users.GetByIdAsync(userId, context.RequestAborted);
        if (user is null)
        {
            await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, "unauthorized", "This account no longer exists.");
            return;
        }

        if (!user.IsActive)
        {
            await WriteErrorAsync(context, StatusCodes.Status403Forbidden, "account_suspended", "This account has been suspended.");
            return;
        }

        var now = clock.UtcNow;
        var touched = false;
        if (user.LastActiveAt is null || now - user.LastActiveAt.Value >= ActivityWriteInterval)
        {
            user.LastActiveAt = now;
            touched = true;
        }

        var role = user.Role.ToString();
        if (!context.User.IsInRole(role))
        {
            ReplaceRoleClaim(context, role);
        }

        if (touched)
        {
            try
            {
                await uow.SaveChangesAsync(context.RequestAborted);
            }
            catch (System.Exception ex)
            {
                Logger.LogWarning(ex, "Could not update the last-active timestamp for user {UserId}.", userId);
            }
        }

        await _next(context);
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out string userId)
    {
        userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? string.Empty;
        return !string.IsNullOrWhiteSpace(userId);
    }

    private static void ReplaceRoleClaim(HttpContext context, string role)
    {
        if (context.User.Identity is not ClaimsIdentity identity)
        {
            return;
        }

        var existing = identity.FindAll(identity.RoleClaimType).ToList();
        foreach (var claim in existing)
        {
            identity.RemoveClaim(claim);
        }

        identity.AddClaim(new Claim(identity.RoleClaimType, role));
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string code, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = code, message });
    }
}

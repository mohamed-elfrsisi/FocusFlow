using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FocusFlow.PL.Middleware;

public class UserAccessMiddleware
{
    private static readonly TimeSpan ActivityWriteInterval = TimeSpan.FromMinutes(1);

    /// <summary>Page a suspended account is sent to. Kept in one place so the allow-list below cannot drift from it.</summary>
    private const string SuspendedPagePath = "/suspended";

    private readonly RequestDelegate _next;
    private readonly ILogger<UserAccessMiddleware> Logger;

    public UserAccessMiddleware(RequestDelegate next, ILogger<UserAccessMiddleware> logger)
    {
        _next = next;
        Logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IUnitOfWork uow, IClock clock)
    {
        // Signing in and out must work for an account that is currently switched off, and the
        // suspended page itself has to stay reachable or the redirect below would loop.
        if (IsAlwaysAllowed(context.Request.Path))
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
            // API and hub clients keep the JSON code they switch on; a browser asking for a page is
            // sent to the page that explains the suspension instead of getting JSON it cannot render.
            if (IsApiRequest(context.Request.Path))
            {
                await WriteErrorAsync(context, StatusCodes.Status403Forbidden, "account_suspended", "This account has been suspended.");
                return;
            }

            if (IsStaticAsset(context.Request.Path))
            {
                await _next(context);
                return;
            }

            context.Response.Redirect(SuspendedPagePath);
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

    private static bool IsAlwaysAllowed(PathString path)
        => path.StartsWithSegments("/api/auth", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments(SuspendedPagePath, StringComparison.OrdinalIgnoreCase);

    private static bool IsApiRequest(PathString path)
        => path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A file request (css, js, images) that reached the middleware is a missing asset; let it 404
    /// instead of answering with a redirect. Legacy ".html" entry points are pages, not assets.
    /// </summary>
    private static bool IsStaticAsset(PathString path)
        => Path.HasExtension(path.Value)
            && !path.Value!.EndsWith(".html", StringComparison.OrdinalIgnoreCase);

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

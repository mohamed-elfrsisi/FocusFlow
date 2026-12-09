using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.Middleware;

public sealed class AudienceTrackingMiddleware
{
    private static readonly string[] IgnoredPrefixes =
    {
        "/api", "/hubs", "/css", "/js", "/images", "/lib", "/_framework", "/health", "/favicon"
    };

    private readonly RequestDelegate _next;
    private readonly IPageVisitQueue _queue;
    private readonly AudienceOptions _options;
    private readonly ILogger<AudienceTrackingMiddleware> _logger;

    public AudienceTrackingMiddleware(
        RequestDelegate next,
        IPageVisitQueue queue,
        IOptions<AudienceOptions> options,
        ILogger<AudienceTrackingMiddleware> logger)
    {
        _next = next;
        _queue = queue;
        _options = options.Value;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        if (!_options.Enabled || !ShouldTrack(context))
        {
            return;
        }

        try
        {
            var userId = context.User.Identity?.IsAuthenticated == true
                ? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                    ?? context.User.FindFirst("sub")?.Value
                : null;

            _queue.TryEnqueue(new PageVisitRecord(
                userId,
                context.Request.Path.Value ?? "/",
                ClientIp(context, _options.TrustForwardedHeaders),
                context.Request.Headers.UserAgent.ToString(),
                context.Request.Headers.Referer.ToString(),
                DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Unable to enqueue page visit.");
        }
    }

    private static bool ShouldTrack(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method) || context.Response.StatusCode >= 400)
        {
            return false;
        }

        var path = context.Request.Path.Value ?? "/";
        if (IgnoredPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var accept = context.Request.Headers.Accept.ToString();
        return accept.Contains("text/html", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".html", StringComparison.OrdinalIgnoreCase)
            || path == "/";
    }

    public static string? ClientIp(HttpContext context, bool trustForwardedHeaders)
    {
        if (trustForwardedHeaders)
        {
            var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                return forwarded.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault();
            }
        }

        return context.Connection.RemoteIpAddress?.ToString();
    }
}

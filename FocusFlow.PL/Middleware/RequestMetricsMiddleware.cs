using System.Diagnostics;
using Microsoft.AspNetCore.Routing;

namespace FocusFlow.PL.Middleware;

public class RequestMetricsMiddleware
{
    private static readonly string[] SkipPrefixes = { "/css", "/js", "/lib", "/images", "/favicon" };

    private readonly RequestDelegate _next;
    private readonly IRequestMetricsCollector _collector;

    public RequestMetricsMiddleware(RequestDelegate next, IRequestMetricsCollector collector)
    {
        _next = next;
        _collector = collector;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "/";
        if (SkipPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var label = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? path;
            _collector.Record(context.Request.Method, label, stopwatch.Elapsed.TotalMilliseconds, context.Response.StatusCode);
        }
    }
}

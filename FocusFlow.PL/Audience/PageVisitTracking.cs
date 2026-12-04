using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using FocusFlow.DAL.Entities;
using FocusFlow.DAL.UnitOfWork.Abstraction;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience;

public record PageVisitRecord(
    string? UserId,
    string Path,
    string? IpAddress,
    string? UserAgent,
    string? Referrer,
    DateTime VisitedAt);

public interface IPageVisitQueue
{
    bool TryEnqueue(PageVisitRecord record);
    IAsyncEnumerable<PageVisitRecord> ReadAllAsync(CancellationToken cancellationToken);
}

public sealed class PageVisitQueue : IPageVisitQueue
{
    private readonly Channel<PageVisitRecord> _channel = Channel.CreateBounded<PageVisitRecord>(
        new BoundedChannelOptions(2048)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    public bool TryEnqueue(PageVisitRecord record) => _channel.Writer.TryWrite(record);

    public IAsyncEnumerable<PageVisitRecord> ReadAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}

public sealed class PageVisitWriter : BackgroundService
{
    private readonly IPageVisitQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PageVisitWriter> _logger;
    private readonly string _hashSalt;

    public PageVisitWriter(
        IPageVisitQueue queue,
        IServiceScopeFactory scopeFactory,
        IOptions<AudienceOptions> options,
        ILogger<PageVisitWriter> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _hashSalt = options.Value.HashSalt;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var record in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var geo = scope.ServiceProvider.GetRequiredService<IGeoIpService>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var location = await geo.LookupAsync(record.IpAddress, stoppingToken);
                var (device, browser) = UserAgentInfo.Parse(record.UserAgent);

                await uow.PageVisits.AddAsync(new PageVisit
                {
                    UserId = record.UserId,
                    Path = Truncate(record.Path, 300) ?? "/",
                    IpHash = HashIp(record.IpAddress, _hashSalt),
                    CountryCode = location?.CountryCode,
                    CountryName = location?.CountryName,
                    Region = Truncate(location?.Region, 120),
                    City = Truncate(location?.City, 120),
                    DeviceType = device,
                    Browser = browser,
                    Referrer = Truncate(record.Referrer, 500),
                    VisitedAt = record.VisitedAt
                }, stoppingToken);

                await uow.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Unable to persist page visit for {Path}.", record.Path);
            }
        }
    }

    private static string? HashIp(string? ip, string? salt)
    {
        if (string.IsNullOrWhiteSpace(ip))
        {
            return null;
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}:{ip}"));
        return Convert.ToHexString(bytes)[..64];
    }

    private static string? Truncate(string? value, int max)
        => string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value : value[..max];
}

public static class UserAgentInfo
{
    public static (string DeviceType, string Browser) Parse(string? userAgent)
    {
        var ua = userAgent ?? string.Empty;
        var device = ua.Contains("bot", StringComparison.OrdinalIgnoreCase)
            || ua.Contains("crawler", StringComparison.OrdinalIgnoreCase)
            || ua.Contains("spider", StringComparison.OrdinalIgnoreCase)
                ? "Bot"
                : ua.Contains("iPad", StringComparison.OrdinalIgnoreCase)
                    || ua.Contains("Tablet", StringComparison.OrdinalIgnoreCase)
                    || (ua.Contains("Android", StringComparison.OrdinalIgnoreCase) && !ua.Contains("Mobile", StringComparison.OrdinalIgnoreCase))
                    ? "Tablet"
                    : ua.Contains("Mobi", StringComparison.OrdinalIgnoreCase)
                        || ua.Contains("Android", StringComparison.OrdinalIgnoreCase)
                        || ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase)
                        ? "Mobile"
                        : "Desktop";

        var browser = ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase)
            ? "Edge"
            : ua.Contains("OPR/", StringComparison.OrdinalIgnoreCase) || ua.Contains("Opera", StringComparison.OrdinalIgnoreCase)
                ? "Opera"
                : ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase)
                    ? "Firefox"
                    : ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase) || ua.Contains("CriOS", StringComparison.OrdinalIgnoreCase)
                        ? "Chrome"
                        : ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase)
                            ? "Safari"
                            : "Other";

        return (device, browser);
    }
}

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

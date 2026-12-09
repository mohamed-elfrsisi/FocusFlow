using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.BackgroundServices;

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

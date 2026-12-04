using FocusFlow.DAL.Entities;
using FocusFlow.DAL.UnitOfWork.Abstraction;

namespace FocusFlow.PL.Services;

public interface IAuthEventLogger
{
    Task LogAsync(
        HttpContext context,
        AuthEventType eventType,
        string? userId,
        string? email,
        string? provider = null,
        CancellationToken cancellationToken = default);
}

public sealed class AuthEventLogger : IAuthEventLogger
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<AuthEventLogger> _logger;

    public AuthEventLogger(IUnitOfWork uow, ILogger<AuthEventLogger> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task LogAsync(
        HttpContext context,
        AuthEventType eventType,
        string? userId,
        string? email,
        string? provider = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _uow.AuthEvents.AddAsync(new AuthEvent
            {
                UserId = userId,
                Email = email,
                EventType = eventType,
                Provider = provider,
                IpAddress = FocusFlow.PL.Audience.AudienceTrackingMiddleware.ClientIp(context, trustForwardedHeaders: false),
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to record auth event {EventType}.", eventType);
        }
    }
}

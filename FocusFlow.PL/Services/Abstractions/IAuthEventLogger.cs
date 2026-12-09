namespace FocusFlow.PL.Services.Abstractions;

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

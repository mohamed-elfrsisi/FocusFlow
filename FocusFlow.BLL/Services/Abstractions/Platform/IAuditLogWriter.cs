namespace FocusFlow.BLL.Services.Abstractions.Platform;

public interface IAuditLogWriter
{
    Task WriteAsync(
        string? adminUserId,
        string adminEmail,
        string action,
        string targetType,
        string? targetId,
        string? details = null,
        CancellationToken cancellationToken = default);
}

namespace FocusFlow.BLL.Services.Abstraction;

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

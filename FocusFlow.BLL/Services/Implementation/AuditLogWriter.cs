namespace FocusFlow.BLL.Services.Implementation;

public class AuditLogWriter : IAuditLogWriter
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public AuditLogWriter(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task WriteAsync(
        string? adminUserId,
        string adminEmail,
        string action,
        string targetType,
        string? targetId,
        string? details = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _uow.AuditLogs.AddAsync(new AuditLog
            {
                AdminUserId = adminUserId,
                AdminEmail = adminEmail,
                Action = action,
                TargetType = targetType,
                TargetId = targetId,
                Details = details,
                CreatedAt = _clock.UtcNow
            }, cancellationToken);

            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }
}

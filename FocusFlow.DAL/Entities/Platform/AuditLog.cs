namespace FocusFlow.DAL.Entities.Platform;

public class AuditLog
{
    public int AuditLogId { get; set; }
    public string? AdminUserId { get; set; }
    public string AdminEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public string? TargetId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

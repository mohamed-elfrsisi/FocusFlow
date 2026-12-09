namespace FocusFlow.DAL.Entities.Moderation;

/// <summary>
/// A moderation report. A report is evidence, not a verdict: only an administrator may
/// resolve it and apply enforcement after reviewing the reported content.
/// </summary>
public class Report
{
    public int ReportId { get; set; }
    public string ReporterId { get; set; } = string.Empty;
    public string? ReportedUserId { get; set; }
    public int? MessageId { get; set; }
    public int? TeamId { get; set; }
    public ReportTargetType TargetType { get; set; } = ReportTargetType.Message;
    public int TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public string? AdminDecision { get; set; }
    public string? AdminReason { get; set; }
    public string? ResolutionNote { get; set; }
    public string? ReviewedByUserId { get; set; }
    public string? ResolvedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public User? Reporter { get; set; }
    public User? ReportedUser { get; set; }
    public Team? Team { get; set; }
    public TeamMessage? Message { get; set; }
    public ICollection<UserWarning> Warnings { get; set; } = new List<UserWarning>();
}

namespace FocusFlow.DAL.Entities.Moderation;

/// <summary>
/// Groups all enforcement for one incident so multiple reports about the same incident do not
/// create duplicate punishments.
/// </summary>
public class ModerationCase
{
    public int ModerationCaseId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int? TeamId { get; set; }
    public int? ReportId { get; set; }
    public ModerationCaseStatus Status { get; set; } = ModerationCaseStatus.Open;
    public string Summary { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public User? User { get; set; }
    public Team? Team { get; set; }
    public Report? Report { get; set; }
    public ICollection<UserWarning> Warnings { get; set; } = new List<UserWarning>();
}

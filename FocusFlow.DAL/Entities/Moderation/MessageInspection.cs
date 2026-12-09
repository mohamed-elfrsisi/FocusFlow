namespace FocusFlow.DAL.Entities.Moderation;

/// <summary>
/// Audit trail for a sensitive moderation inspection of reported message content.
/// Administrators never get blanket access to private conversations; every inspection is recorded.
/// </summary>
public class MessageInspection
{
    public int MessageInspectionId { get; set; }
    public string AdminUserId { get; set; } = string.Empty;
    public int? ReportId { get; set; }
    public int MessageId { get; set; }
    public string ReviewReason { get; set; } = string.Empty;
    public DateTime AccessedAt { get; set; }
}

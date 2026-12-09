namespace FocusFlow.DAL.Entities.Moderation;

public class UserWarning
{
    public int UserWarningId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int ModerationCaseId { get; set; }
    public int WarningNumber { get; set; }
    public ViolationType ViolationType { get; set; }
    public bool IsStrike { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? EvidenceReference { get; set; }
    public string IssuedByUserId { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public WarningStatus Status { get; set; } = WarningStatus.Active;
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAt { get; set; }

    public User? User { get; set; }
    public ModerationCase? ModerationCase { get; set; }
    public ICollection<ModerationAppeal> Appeals { get; set; } = new List<ModerationAppeal>();
}

namespace FocusFlow.DAL.Entities.Moderation;

public class ModerationAppeal
{
    public int ModerationAppealId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int? UserWarningId { get; set; }
    public int? UserRestrictionId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public AppealStatus Status { get; set; } = AppealStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? DecisionReason { get; set; }

    public User? User { get; set; }
    public UserWarning? Warning { get; set; }
    public UserRestriction? Restriction { get; set; }
}

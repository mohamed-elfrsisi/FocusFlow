namespace FocusFlow.DAL.Entities.Moderation;

public class UserRestriction
{
    public int UserRestrictionId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public RestrictionType Type { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int? ReportId { get; set; }
    public string IssuedByUserId { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? RevokedAt { get; set; }
    public string? RevokedByUserId { get; set; }

    public User? User { get; set; }
    public Report? Report { get; set; }
    public ICollection<ModerationAppeal> Appeals { get; set; } = new List<ModerationAppeal>();
}

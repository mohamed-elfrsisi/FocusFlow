namespace FocusFlow.DAL.Entities.Community;

/// <summary>One detected spam attempt. Kept as an audit trail for the team owner.</summary>
public class SpamIncident
{
    public int IncidentId { get; set; }
    public int TeamId { get; set; }
    public int? ChannelId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public SpamReason Reason { get; set; }
    public SpamAction Action { get; set; }
    public string ContentSample { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public User User { get; set; } = null!;
}

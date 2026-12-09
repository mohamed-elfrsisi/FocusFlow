namespace FocusFlow.DAL.Entities.Teams;

public class TeamInvitation
{
    public int InvitationId { get; set; }
    public int TeamId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public InvitationSource Source { get; set; }
    public InvitationStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? RespondedAt { get; set; }

    public Team Team { get; set; } = null!;
    public User User { get; set; } = null!;
}

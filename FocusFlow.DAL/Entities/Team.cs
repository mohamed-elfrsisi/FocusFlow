namespace FocusFlow.DAL.Entities;

public class Team
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public StudyMode StudyMode { get; set; }
    public string JoinToken { get; set; } = string.Empty;
    public AccessMode AccessMode { get; set; } = AccessMode.Closed;
    public DateTime CreatedAt { get; set; }

    public User Owner { get; set; } = null!;
    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
    public ICollection<TeamInvitation> Invitations { get; set; } = new List<TeamInvitation>();
    public ICollection<TeamTask> Tasks { get; set; } = new List<TeamTask>();
    public ICollection<TeamMessage> Messages { get; set; } = new List<TeamMessage>();
    public ICollection<FocusSession> Sessions { get; set; } = new List<FocusSession>();
}

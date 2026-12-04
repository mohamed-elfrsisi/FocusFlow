namespace FocusFlow.DAL.Entities;

public class TeamMember
{
    public int TeamMemberId { get; set; }
    public int TeamId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public TeamRole Role { get; set; }
    public DateTime JoinedAt { get; set; }
    public int TotalCompleted { get; set; }

    public Team Team { get; set; } = null!;
    public User User { get; set; } = null!;
}

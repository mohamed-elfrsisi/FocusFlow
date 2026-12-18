namespace FocusFlow.DAL.Entities.Teams;

public class TeamTask
{
    public int TeamTaskId { get; set; }
    public int TeamId { get; set; }
    public string Title { get; set; } = string.Empty;
    public TaskPriority Priority { get; set; }
    public bool IsDone { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? AssignedToUserId { get; set; }
    public string? AssignedByUserId { get; set; }
    public TaskAssignmentStatus? AssignmentStatus { get; set; }
    public TaskPriority? MemberPriority { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? RespondedAt { get; set; }

    public Team Team { get; set; } = null!;
    public User? AssignedTo { get; set; }
    public User? AssignedBy { get; set; }
}

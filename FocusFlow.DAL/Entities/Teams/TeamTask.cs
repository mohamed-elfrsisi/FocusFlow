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

    public Team Team { get; set; } = null!;
}

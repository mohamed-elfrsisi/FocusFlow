namespace FocusFlow.DAL.Entities.Planning;

public class TaskItem
{
    public int TaskId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public TaskPriority Priority { get; set; }
    public string? Quadrant { get; set; }
    public DateOnly DueDate { get; set; }
    public bool IsDone { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
}

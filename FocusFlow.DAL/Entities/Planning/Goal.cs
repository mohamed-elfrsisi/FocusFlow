namespace FocusFlow.DAL.Entities.Planning;

public class Goal
{
    public int GoalId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public GoalType GoalType { get; set; }
    public int TargetTasks { get; set; }
    public DateOnly StartDate { get; set; }

    public User User { get; set; } = null!;
}

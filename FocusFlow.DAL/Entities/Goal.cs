namespace FocusFlow.DAL.Entities;

public class Goal
{
    public int GoalId { get; set; }
    public int UserId { get; set; }
    public GoalType GoalType { get; set; }
    public int TargetTasks { get; set; }
    public DateOnly StartDate { get; set; }

    public User User { get; set; } = null!;
}

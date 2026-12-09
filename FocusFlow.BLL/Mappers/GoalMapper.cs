namespace FocusFlow.BLL.Mappers;

public static class GoalMapper
{
    public static GoalDto ToDto(Goal goal) => new(goal.GoalType.ToString(), goal.TargetTasks);
}

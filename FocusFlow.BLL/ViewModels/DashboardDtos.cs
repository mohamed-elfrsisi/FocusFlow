namespace FocusFlow.BLL.ViewModels;

public record GoalDto(string GoalType, int TargetTasks);
public record UpdateGoalRequest(int TargetTasks);
public record GoalProgressDto(int Target, int Done);
public record GoalsProgressDto(GoalProgressDto Daily, GoalProgressDto Weekly);
public record ChartPointDto(DateOnly Date, int Count);
public record TeamProgressDto(int TeamId, string Name, int TotalCompleted);
public record DashboardDto(
    GoalsProgressDto Goals,
    IReadOnlyList<ChartPointDto> WeekChart,
    IReadOnlyList<TeamProgressDto> Teams,
    int LibraryCount,
    int OpenTasksCount);

namespace FocusFlow.BLL.DTOs.Planning;

public record DashboardDto(
    GoalsProgressDto Goals,
    IReadOnlyList<ChartPointDto> WeekChart,
    IReadOnlyList<TeamProgressDto> Teams,
    int LibraryCount,
    int OpenTasksCount);

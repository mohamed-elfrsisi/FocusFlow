namespace FocusFlow.BLL.DTOs.Administration.Analytics;

public record AdminUserAnalyticsDto(
    string UserId,
    string FullName,
    double TotalStudyHours,
    double DailyStudyMinutes,
    double WeeklyStudyMinutes,
    double MonthlyStudyMinutes,
    int CompletedTasks,
    int PendingTasks,
    double CompletionRate,
    int ActiveDays,
    int TeamsJoined,
    int MessagesSent,
    IReadOnlyList<AdminChartPointDto> StudyTrend,
    IReadOnlyList<AdminChartPointDto> TaskTrend,
    IReadOnlyList<AdminChartPointDto> TeamParticipation);

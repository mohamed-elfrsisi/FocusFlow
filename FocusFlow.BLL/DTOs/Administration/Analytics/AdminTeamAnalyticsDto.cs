namespace FocusFlow.BLL.DTOs.Administration.Analytics;

public record AdminTeamAnalyticsDto(
    int TeamId,
    string TeamName,
    double TotalStudyHours,
    int ActiveMembers,
    int TotalMembers,
    int CompletedTeamTasks,
    double TaskCompletionRate,
    int MessagesSent,
    IReadOnlyList<AdminChartPointDto> ActivityTrend,
    IReadOnlyList<AdminChartPointDto> MemberParticipation,
    double GrowthPerWeek);

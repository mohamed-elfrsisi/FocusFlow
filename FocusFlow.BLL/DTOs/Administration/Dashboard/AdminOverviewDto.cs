namespace FocusFlow.BLL.DTOs.Administration.Dashboard;

// ---------------------------------------------------------------------------
// Dashboard / audit
// ---------------------------------------------------------------------------

public record AdminOverviewDto(
    int TotalUsers,
    int ActiveUsers,
    int SuspendedUsers,
    int BannedUsers,
    int AdminUsers,
    int NewUsersLast30Days,
    int TotalTeams,
    int ActiveTeams,
    int LockedTeams,
    int PendingReports,
    int EscalatedReports,
    int ActiveWarnings,
    int PendingAppeals,
    int TotalMessages,
    int TotalTasksCompleted,
    double TotalStudyHours,
    int AuditEvents,
    int ActiveSessions,
    DateTime GeneratedAt,
    int TotalTasks = 0,
    int PendingTasks = 0);

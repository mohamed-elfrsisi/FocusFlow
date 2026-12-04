namespace FocusFlow.BLL.ViewModels;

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
    DateTime GeneratedAt);

public record AdminAuditLogDto(
    int AuditLogId,
    string AdminEmail,
    string Action,
    string TargetType,
    string? TargetId,
    string? Details,
    DateTime CreatedAt);

public record AdminAuditLogListDto(
    IReadOnlyList<AdminAuditLogDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

// ---------------------------------------------------------------------------
// Users
// ---------------------------------------------------------------------------

public record AdminUserDto(
    string UserId,
    string FullName,
    string Email,
    string? ProfileImageUrl,
    string Role,
    bool IsActive,
    bool EmailVerified,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    DateTime? LastActiveAt);

public record AdminUserListItemDto(
    string UserId,
    string FullName,
    string Email,
    string Role,
    string AccountStatus,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    int TeamCount,
    int MessageCount,
    int ReportCount,
    int WarningCount,
    int StrikeCount);

public record AdminUserListDto(
    IReadOnlyList<AdminUserListItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

public record AdminUserTeamDto(
    int TeamId,
    string TeamName,
    string Role,
    DateTime JoinedAt,
    int TotalCompleted);

public record AdminUserWarningDto(
    int UserWarningId,
    int WarningNumber,
    string ViolationType,
    bool IsStrike,
    string Reason,
    string Status,
    string IssuedBy,
    DateTime IssuedAt,
    string? EvidenceReference);

public record AdminUserDetailDto(
    string UserId,
    string FullName,
    string Email,
    string? ProfileImageUrl,
    string Role,
    string AccountStatus,
    bool IsActive,
    bool EmailVerified,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    DateTime? LastActiveAt,
    int TeamCount,
    int MessageCount,
    int ReportCount,
    int WarningCount,
    int StrikeCount,
    int CompletedTasks,
    int PendingTasks,
    double TotalStudyHours,
    int ActiveDays,
    IReadOnlyList<AdminUserTeamDto> Teams,
    IReadOnlyList<AdminUserWarningDto> Warnings,
    IReadOnlyList<AdminReportListItemDto> Reports,
    IReadOnlyList<AdminAuditLogDto> AuditHistory);

public record AdminCreateUserRequest(string FullName, string Email, string Password, string Role);
public record AdminUpdateUserRequest(string FullName, bool EmailNotificationsEnabled);
public record AdminRoleRequest(string Role);
public record AdminSuspendRequest(string Reason, int? Days);
public record AdminBanRequest(string Reason);

// ---------------------------------------------------------------------------
// Teams
// ---------------------------------------------------------------------------

public record AdminTeamListItemDto(
    int TeamId,
    string TeamName,
    string OwnerName,
    string OwnerEmail,
    int MemberCount,
    DateTime CreatedAt,
    int TotalMessages,
    double StudyHours,
    int CompletedTasks,
    int ReportCount,
    string Status);

public record AdminTeamListDto(
    IReadOnlyList<AdminTeamListItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

public record AdminTeamMemberDto(
    string UserId,
    string FullName,
    string Email,
    string Role,
    DateTime JoinedAt,
    int TotalCompleted,
    string AccountStatus);

public record AdminTeamDetailDto(
    int TeamId,
    string TeamName,
    string StudyMode,
    string AccessMode,
    string OwnerName,
    string OwnerEmail,
    DateTime CreatedAt,
    bool IsLocked,
    string? LockReason,
    bool IsOwnerless,
    int MemberCount,
    int TotalMessages,
    double StudyHours,
    int CompletedTeamTasks,
    int TotalTeamTasks,
    int ReportCount,
    IReadOnlyList<AdminTeamMemberDto> Members,
    IReadOnlyList<AdminReportListItemDto> Reports,
    IReadOnlyList<AdminAuditLogDto> AuditHistory);

public record AdminTeamActionRequest(string Reason);
public record AdminTransferOwnershipRequest(string NewOwnerUserId, string Reason);

// ---------------------------------------------------------------------------
// Moderation: reports, warnings, bans, appeals
// ---------------------------------------------------------------------------

public record AdminMessageDto(
    int MessageId,
    int TeamId,
    string SenderId,
    string SenderName,
    string Content,
    DateTime SentAt,
    bool IsReported);

public record AdminReportListItemDto(
    int ReportId,
    string TargetType,
    string Reason,
    string Status,
    string ReporterName,
    string? ReportedUserName,
    int? TeamId,
    string? TeamName,
    int? MessageId,
    DateTime CreatedAt,
    DateTime? ReviewedAt,
    string? AdminDecision);

public record AdminReportListDto(
    IReadOnlyList<AdminReportListItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

public record AdminReportDetailDto(
    AdminReportListItemDto Report,
    string? ReportedMessage,
    IReadOnlyList<AdminMessageDto> Context,
    IReadOnlyList<AdminUserWarningDto> ReportedUserWarnings,
    IReadOnlyList<AdminReportListItemDto> RelatedReports,
    AdminTeamListItemDto? Team,
    string? ReportedUserStatus,
    string Note);

public record ModerationActionRequest(string Action, string Reason, string? ViolationType, bool? IsStrike);

public record AdminWarningDto(
    int UserWarningId,
    string UserId,
    string UserName,
    string UserEmail,
    int WarningNumber,
    string ViolationType,
    bool IsStrike,
    string Reason,
    string Status,
    string IssuedBy,
    DateTime IssuedAt);

public record AdminRestrictionDto(
    int UserRestrictionId,
    string UserId,
    string UserName,
    string UserEmail,
    string Type,
    string Reason,
    string? ReportReference,
    string IssuedBy,
    DateTime IssuedAt,
    DateTime? ExpiresAt,
    bool IsActive);

public record AdminAppealDto(
    int ModerationAppealId,
    string UserId,
    string UserName,
    string UserEmail,
    string Target,
    string Reason,
    string Status,
    DateTime CreatedAt,
    string? ReviewedBy,
    DateTime? ReviewedAt,
    string? DecisionReason);

public record AdminAppealDecisionRequest(string Decision, string Reason);

public record AdminModerationQueueDto(
    IReadOnlyList<AdminReportListItemDto> Reports,
    IReadOnlyList<AdminWarningDto> Warnings,
    IReadOnlyList<AdminRestrictionDto> Restrictions,
    IReadOnlyList<AdminAppealDto> Appeals);

public record SubmitReportRequest(string TargetType, int TargetId, string Reason, string? Details);
public record SubmitAppealRequest(int? WarningId, int? RestrictionId, string Reason);

// ---------------------------------------------------------------------------
// Analytics
// ---------------------------------------------------------------------------

public record AdminChartPointDto(string Label, double Value);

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

public record AdminFeatureUsageDto(string Feature, int Count);
public record AdminCountryStatDto(string Country, string CountryCode, int Visitors, int ActiveUsers, int NewRegistrations);

public record AdminGlobalAnalyticsDto(
    int ActiveUsers7d,
    int NewRegistrations30d,
    int TotalSessions,
    int TotalMessages,
    IReadOnlyList<AdminChartPointDto> RegistrationsTrend,
    IReadOnlyList<AdminChartPointDto> ActivityTrend,
    IReadOnlyList<AdminFeatureUsageDto> FeatureUsage,
    IReadOnlyList<AdminChartPointDto> DeviceDistribution,
    IReadOnlyList<AdminChartPointDto> BrowserDistribution,
    IReadOnlyList<AdminCountryStatDto> Countries,
    string GeographicNote);

public record AdminLocationVisitDto(
    string Country,
    string CountryCode,
    string? City,
    string Path,
    string DeviceType,
    string Browser,
    DateTime VisitedAt,
    bool Authenticated);

public record AdminAudienceDto(
    int TotalVisits,
    int UniqueVisitors,
    IReadOnlyList<AdminCountryStatDto> Countries,
    IReadOnlyList<AdminChartPointDto> DeviceDistribution,
    IReadOnlyList<AdminChartPointDto> BrowserDistribution,
    IReadOnlyList<AdminLocationVisitDto> RecentVisits,
    string Note);

// ---------------------------------------------------------------------------
// Performance monitoring
// ---------------------------------------------------------------------------

public record AdminEndpointMetricDto(
    string Endpoint,
    string Method,
    int Requests,
    double AverageMs,
    double P95Ms,
    double ErrorRate);

public record AdminMetricAvailabilityDto(string Metric, string Status, string Detail);

public record AdminPerformanceDto(
    DateTime StartedAt,
    double UptimeHours,
    int TotalRequests,
    double RequestsPerMinute,
    double P50Ms,
    double P95Ms,
    double P99Ms,
    double ErrorRate,
    IReadOnlyList<AdminEndpointMetricDto> SlowestEndpoints,
    IReadOnlyList<AdminEndpointMetricDto> MostCalledEndpoints,
    IReadOnlyList<AdminChartPointDto> RequestsTrend,
    bool HealthHealthy,
    string HealthStatus,
    long ProcessMemoryBytes,
    int ThreadCount,
    IReadOnlyList<AdminMetricAvailabilityDto> DatabaseMetrics,
    IReadOnlyList<AdminMetricAvailabilityDto> InfrastructureMetrics);

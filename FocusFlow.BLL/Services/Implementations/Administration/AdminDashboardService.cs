namespace FocusFlow.BLL.Services.Implementations.Administration;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public AdminDashboardService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var since = now.AddDays(-30);

        var totalUsers = await _uow.Users.CountAsync(_ => true, cancellationToken);
        var activeUsers = await _uow.Users.CountAsync(u => u.IsActive, cancellationToken);
        var adminUsers = await _uow.Users.CountAsync(u => u.Role == UserRole.Admin, cancellationToken);
        var newUsers = await _uow.Users.CountAsync(u => u.CreatedAt >= since, cancellationToken);

        var bannedUsers = await _uow.UserRestrictions.Query().AsNoTracking()
            .Where(r => r.IsActive && r.Type == RestrictionType.Ban)
            .Select(r => r.UserId)
            .Distinct()
            .CountAsync(cancellationToken);
        var suspendedUsers = await _uow.UserRestrictions.Query().AsNoTracking()
            .Where(r => r.IsActive
                && r.Type == RestrictionType.Suspension
                && (r.ExpiresAt == null || r.ExpiresAt > now))
            .Select(r => r.UserId)
            .Distinct()
            .CountAsync(cancellationToken);

        var totalTeams = await _uow.Teams.CountAsync(_ => true, cancellationToken);
        var lockedTeams = await _uow.Teams.CountAsync(t => t.IsLocked, cancellationToken);
        var activeTeams = Math.Max(0, totalTeams - lockedTeams);

        var pendingReports = await _uow.Reports.CountAsync(
            r => r.Status == ReportStatus.Pending || r.Status == ReportStatus.Open || r.Status == ReportStatus.UnderReview,
            cancellationToken);
        var escalatedReports = await _uow.Reports.CountAsync(r => r.Status == ReportStatus.Escalated, cancellationToken);
        var activeWarnings = await _uow.UserWarnings.CountAsync(w => w.Status == WarningStatus.Active, cancellationToken);
        var pendingAppeals = await _uow.ModerationAppeals.CountAsync(
            a => a.Status == AppealStatus.Pending || a.Status == AppealStatus.UnderReview,
            cancellationToken);

        var totalMessages = await _uow.TeamMessages.CountAsync(_ => true, cancellationToken);
        var totalTasks = await _uow.Tasks.CountAsync(_ => true, cancellationToken);
        var totalTasksCompleted = await _uow.Tasks.CountAsync(t => t.IsDone, cancellationToken);
        var pendingTasks = Math.Max(0, totalTasks - totalTasksCompleted);
        var auditEvents = await _uow.AuditLogs.CountAsync(_ => true, cancellationToken);
        var activeSessions = await _uow.Sessions.Query().AsNoTracking()
            .CountAsync(s => s.Status == SessionStatus.Active
                && s.Participants.Any(p => p.LeftAt == null), cancellationToken);

        var studyMinutes = await UserStudyMinutesAllAsync(now, cancellationToken);

        return new AdminOverviewDto(
            totalUsers,
            activeUsers,
            suspendedUsers,
            bannedUsers,
            adminUsers,
            newUsers,
            totalTeams,
            activeTeams,
            lockedTeams,
            pendingReports,
            escalatedReports,
            activeWarnings,
            pendingAppeals,
            totalMessages,
            totalTasksCompleted,
            Math.Round(studyMinutes / 60.0, 1),
            auditEvents,
            activeSessions,
            now,
            totalTasks,
            pendingTasks);
    }

    private async Task<double> UserStudyMinutesAllAsync(DateTime now, CancellationToken cancellationToken)
    {
        var participants = await _uow.Participants.Query().AsNoTracking()
            .Include(p => p.Session)
            .Select(p => new { p.JoinedAt, p.LeftAt, p.Session.EndedAt })
            .ToListAsync(cancellationToken);

        double minutes = 0;
        foreach (var participant in participants)
        {
            var end = participant.LeftAt ?? participant.EndedAt ?? now;
            if (end > participant.JoinedAt)
            {
                minutes += (end - participant.JoinedAt).TotalMinutes;
            }
        }

        return minutes;
    }

    public async Task<AdminAuditLogListDto> GetAuditLogsAsync(
        string? search,
        string? action,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (safePage, safeSize, skip) = AdminHelpers.Paging(page, pageSize);
        var query = _uow.AuditLogs.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a => a.AdminEmail.Contains(term)
                || a.Action.Contains(term)
                || (a.Details != null && a.Details.Contains(term))
                || (a.TargetId != null && a.TargetId.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(a => a.Action == action);
        }

        var total = await query.CountAsync(cancellationToken);
        var logs = await query.OrderByDescending(a => a.CreatedAt)
            .Skip(skip)
            .Take(safeSize)
            .Select(a => new AdminAuditLogDto(a.AuditLogId, a.AdminEmail, a.Action, a.TargetType, a.TargetId, a.Details, a.CreatedAt))
            .ToListAsync(cancellationToken);

        return new AdminAuditLogListDto(logs, total, safePage, safeSize, AdminHelpers.TotalPages(total, safeSize));
    }

    public async Task<IReadOnlyList<AdminAuditLogDto>> GetRecentAuditAsync(int take, CancellationToken cancellationToken = default)
    {
        var size = Math.Clamp(take, 1, 100);
        return await _uow.AuditLogs.Query().AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Take(size)
            .Select(a => new AdminAuditLogDto(a.AuditLogId, a.AdminEmail, a.Action, a.TargetType, a.TargetId, a.Details, a.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}

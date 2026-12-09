namespace FocusFlow.BLL.Services.Implementations.Administration;

public class AdminAnalyticsService : IAdminAnalyticsService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public AdminAnalyticsService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<AdminUserAnalyticsDto> GetUserAnalyticsAsync(string userId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var now = _clock.UtcNow;
        var from = (fromUtc ?? AdminHelpers.DefaultFrom(now)).Date;
        var to = (toUtc ?? now).Date.AddDays(1);

        var completedTasks = await _uow.Tasks.Query().AsNoTracking()
            .Where(t => t.UserId == userId && t.IsDone && t.CompletedAt != null && t.CompletedAt >= from && t.CompletedAt < to)
            .Select(t => t.CompletedAt!.Value)
            .ToListAsync(cancellationToken);

        var pendingTasks = await _uow.Tasks.CountAsync(t => t.UserId == userId && !t.IsDone, cancellationToken);
        var totalCompleted = await _uow.Tasks.CountAsync(t => t.UserId == userId && t.IsDone, cancellationToken);
        var completionRate = totalCompleted + pendingTasks == 0
            ? 0
            : Math.Round(totalCompleted * 100.0 / (totalCompleted + pendingTasks), 1);

        var messages = await _uow.TeamMessages.Query().AsNoTracking()
            .Where(m => m.SenderId == userId && m.SentAt >= from && m.SentAt < to)
            .Select(m => m.SentAt)
            .ToListAsync(cancellationToken);

        var participations = await _uow.Participants.Query().AsNoTracking()
            .Include(p => p.Session)
            .Where(p => p.UserId == userId && p.Session.StartedAt >= from && p.Session.StartedAt < to)
            .Select(p => new { p.JoinedAt, p.LeftAt, p.Session.StartedAt, p.Session.EndedAt })
            .ToListAsync(cancellationToken);

        var totalStudyMinutes = await AdminHelpers.UserStudyMinutesAsync(_uow, userId, null, null, now, cancellationToken);
        var dailyStudy = await AdminHelpers.UserStudyMinutesAsync(_uow, userId, now.Date, now.Date.AddDays(1), now, cancellationToken);
        var weeklyStudy = await AdminHelpers.UserStudyMinutesAsync(_uow, userId, now.Date.AddDays(-6), now.Date.AddDays(1), now, cancellationToken);
        var monthlyStudy = await AdminHelpers.UserStudyMinutesAsync(_uow, userId, now.Date.AddDays(-29), now.Date.AddDays(1), now, cancellationToken);

        var studyByDay = participations
            .GroupBy(p => p.StartedAt.Date)
            .ToDictionary(g => g.Key, g => g.Sum(p =>
            {
                var end = p.LeftAt ?? p.EndedAt ?? now;
                return end > p.JoinedAt ? (end - p.JoinedAt).TotalMinutes : 0;
            }));

        var studyTrend = new List<AdminChartPointDto>();
        for (var day = from; day < to; day = day.AddDays(1))
        {
            studyTrend.Add(new AdminChartPointDto(day.ToString("MM/dd"), Math.Round(studyByDay.GetValueOrDefault(day), 0)));
        }

        var taskTrend = AdminHelpers.BuildDailySeries(from, to.AddDays(-1), completedTasks, "No data");

        var memberships = await _uow.TeamMembers.Query().AsNoTracking()
            .Include(m => m.Team)
            .Where(m => m.UserId == userId)
            .ToListAsync(cancellationToken);

        var teamParticipation = memberships
            .OrderByDescending(m => m.TotalCompleted)
            .Select(m => new AdminChartPointDto(m.Team.TeamName, m.TotalCompleted))
            .ToList();

        var activeDays = completedTasks.Select(d => d.Date)
            .Concat(participations.Select(p => p.StartedAt.Date))
            .Distinct()
            .Count();

        return new AdminUserAnalyticsDto(
            user.UserId,
            user.FullName,
            Math.Round(totalStudyMinutes / 60.0, 1),
            Math.Round(dailyStudy, 0),
            Math.Round(weeklyStudy, 0),
            Math.Round(monthlyStudy, 0),
            completedTasks.Count,
            pendingTasks,
            completionRate,
            activeDays,
            memberships.Count,
            messages.Count,
            studyTrend,
            taskTrend,
            teamParticipation);
    }

    public async Task<AdminTeamAnalyticsDto> GetTeamAnalyticsAsync(int teamId, DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var team = await _uow.Teams.Query().AsNoTracking().Include(t => t.Owner)
            .FirstOrDefaultAsync(t => t.TeamId == teamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        var now = _clock.UtcNow;
        var from = (fromUtc ?? AdminHelpers.DefaultFrom(now)).Date;
        var to = (toUtc ?? now).Date.AddDays(1);

        var members = await _uow.TeamMembers.Query().AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.TeamId == teamId)
            .ToListAsync(cancellationToken);

        var activeMembers = members.Count(m => m.User.IsActive);
        var teamTasks = await _uow.TeamTasks.Query().AsNoTracking()
            .Where(t => t.TeamId == teamId)
            .ToListAsync(cancellationToken);
        var completedTasks = teamTasks.Count(t => t.IsDone);
        var completionRate = teamTasks.Count == 0 ? 0 : Math.Round(completedTasks * 100.0 / teamTasks.Count, 1);

        var messageTimes = await _uow.TeamMessages.Query().AsNoTracking()
            .Where(m => m.TeamId == teamId && m.SentAt >= from && m.SentAt < to)
            .Select(m => m.SentAt)
            .ToListAsync(cancellationToken);

        var taskTimes = teamTasks
            .Where(t => t.IsDone && t.CompletedAt != null && t.CompletedAt >= from && t.CompletedAt < to)
            .Select(t => t.CompletedAt!.Value)
            .ToList();

        var sessionTimes = await _uow.Sessions.Query().AsNoTracking()
            .Where(s => s.TeamId == teamId && s.StartedAt >= from && s.StartedAt < to)
            .Select(s => s.StartedAt)
            .ToListAsync(cancellationToken);

        var activity = messageTimes.Concat(taskTimes).Concat(sessionTimes).ToList();
        var activityTrend = AdminHelpers.BuildDailySeries(from, to.AddDays(-1), activity, "No data");

        var studyMinutes = await AdminHelpers.TeamStudyMinutesAsync(_uow, teamId, null, null, now, cancellationToken);

        var memberParticipation = members
            .OrderByDescending(m => m.TotalCompleted)
            .Select(m => new AdminChartPointDto(m.User.FullName, m.TotalCompleted))
            .ToList();

        var growth = members.Count(m => m.JoinedAt >= now.AddDays(-7));

        return new AdminTeamAnalyticsDto(
            team.TeamId,
            team.TeamName,
            Math.Round(studyMinutes / 60.0, 1),
            activeMembers,
            members.Count,
            completedTasks,
            completionRate,
            messageTimes.Count,
            activityTrend,
            memberParticipation,
            growth);
    }

    public async Task<AdminGlobalAnalyticsDto> GetGlobalAnalyticsAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var from = (fromUtc ?? AdminHelpers.DefaultFrom(now)).Date;
        var to = (toUtc ?? now).Date.AddDays(1);

        var activeUsers7d = await _uow.Users.CountAsync(
            u => u.LastActiveAt >= now.AddDays(-7) || u.LastLoginAt >= now.AddDays(-7), cancellationToken);
        var newRegistrations30d = await _uow.Users.CountAsync(u => u.CreatedAt >= now.AddDays(-30), cancellationToken);
        var totalSessions = await _uow.Sessions.CountAsync(_ => true, cancellationToken);
        var totalMessages = await _uow.TeamMessages.CountAsync(_ => true, cancellationToken);

        var registrationTimes = await _uow.Users.Query().AsNoTracking()
            .Where(u => u.CreatedAt >= from && u.CreatedAt < to)
            .Select(u => u.CreatedAt)
            .ToListAsync(cancellationToken);
        var registrationsTrend = AdminHelpers.BuildDailySeries(from, to.AddDays(-1), registrationTimes, "No data");

        var taskTimes = await _uow.Tasks.Query().AsNoTracking()
            .Where(t => t.IsDone && t.CompletedAt != null && t.CompletedAt >= from && t.CompletedAt < to)
            .Select(t => t.CompletedAt!.Value)
            .ToListAsync(cancellationToken);
        var messageTimes = await _uow.TeamMessages.Query().AsNoTracking()
            .Where(m => m.SentAt >= from && m.SentAt < to)
            .Select(m => m.SentAt)
            .ToListAsync(cancellationToken);
        var sessionTimes = await _uow.Sessions.Query().AsNoTracking()
            .Where(s => s.StartedAt >= from && s.StartedAt < to)
            .Select(s => s.StartedAt)
            .ToListAsync(cancellationToken);
        var loginTimes = await _uow.AuthEvents.Query().AsNoTracking()
            .Where(e => e.EventType == AuthEventType.LoginSuccess && e.CreatedAt >= from && e.CreatedAt < to)
            .Select(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
        var visitTimes = await _uow.PageVisits.Query().AsNoTracking()
            .Where(v => v.VisitedAt >= from && v.VisitedAt < to)
            .Select(v => v.VisitedAt)
            .ToListAsync(cancellationToken);

        var allActivityTimes = taskTimes.Concat(messageTimes).Concat(sessionTimes).Concat(loginTimes).Concat(visitTimes).ToList();
        var activityTrend = AdminHelpers.BuildDailySeries(from, to.AddDays(-1), allActivityTimes, "No data");

        var hourCounts = allActivityTimes
            .GroupBy(t => t.Hour)
            .ToDictionary(g => g.Key, g => g.Count());
        var peakHours = Enumerable.Range(0, 24)
            .Select(h => new AdminChartPointDto($"{h:00}:00", hourCounts.GetValueOrDefault(h, 0)))
            .ToList();
        var maxHour = peakHours.OrderByDescending(p => p.Value).FirstOrDefault();
        var peakHourSummary = maxHour is not null && maxHour.Value > 0
            ? $"Peak load at {maxHour.Label} UTC ({maxHour.Value:0} events)"
            : "No hourly traffic recorded yet";

        var features = new List<AdminFeatureUsageDto>
        {
            new("Personal Tasks", await _uow.Tasks.CountAsync(_ => true, cancellationToken)),
            new("Team Chat", totalMessages),
            new("Team Tasks", await _uow.TeamTasks.CountAsync(_ => true, cancellationToken)),
            new("Study Sessions", totalSessions),
            new("Teams", await _uow.Teams.CountAsync(_ => true, cancellationToken)),
            new("Library Items", await _uow.Library.CountAsync(_ => true, cancellationToken)),
            new("Goals", await _uow.Goals.CountAsync(_ => true, cancellationToken))
        };

        var audience = await BuildAudienceAsync(from, to, includeRecentVisits: false, cancellationToken);

        return new AdminGlobalAnalyticsDto(
            activeUsers7d,
            newRegistrations30d,
            totalSessions,
            totalMessages,
            registrationsTrend,
            activityTrend,
            features.OrderByDescending(f => f.Count).ToList(),
            audience.DeviceDistribution,
            audience.BrowserDistribution,
            audience.Countries,
            audience.Note,
            peakHours,
            peakHourSummary);
    }

    public async Task<AdminAudienceDto> GetAudienceAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var from = (fromUtc ?? AdminHelpers.DefaultFrom(now)).Date;
        var to = (toUtc ?? now).Date.AddDays(1);
        return await BuildAudienceAsync(from, to, includeRecentVisits: true, cancellationToken);
    }

    private async Task<AdminAudienceDto> BuildAudienceAsync(
        DateTime from,
        DateTime to,
        bool includeRecentVisits,
        CancellationToken cancellationToken)
    {
        var visits = _uow.PageVisits.Query().AsNoTracking()
            .Where(v => v.VisitedAt >= from && v.VisitedAt < to);

        var totalVisits = await visits.CountAsync(cancellationToken);
        var uniqueVisitors = await visits.Where(v => v.IpHash != null)
            .Select(v => v.IpHash)
            .Distinct()
            .CountAsync(cancellationToken);

        var countryRows = await visits
            .Where(v => v.CountryCode != null && v.CountryName != null)
            .GroupBy(v => new { v.CountryCode, v.CountryName })
            .Select(g => new
            {
                g.Key.CountryCode,
                g.Key.CountryName,
                Visitors = g.Where(v => v.IpHash != null).Select(v => v.IpHash).Distinct().Count(),
                ActiveUsers = g.Where(v => v.UserId != null).Select(v => v.UserId).Distinct().Count()
            })
            .OrderByDescending(row => row.Visitors)
            .Take(50)
            .ToListAsync(cancellationToken);

        var registrationRows = await visits
            .Where(v => v.CountryCode != null && v.CountryName != null && v.UserId != null)
            .Join(_uow.Users.Query().AsNoTracking()
                    .Where(u => u.CreatedAt >= from && u.CreatedAt < to),
                v => v.UserId,
                u => u.UserId,
                (v, u) => new { v.CountryCode, v.CountryName, v.UserId })
            .GroupBy(row => new { row.CountryCode, row.CountryName })
            .Select(g => new
            {
                g.Key.CountryCode,
                g.Key.CountryName,
                NewRegistrations = g.Select(row => row.UserId).Distinct().Count()
            })
            .ToListAsync(cancellationToken);

        var registrationsByCountry = registrationRows.ToDictionary(
            row => (row.CountryCode, row.CountryName),
            row => row.NewRegistrations);

        var countries = countryRows
            .Select(row => new AdminCountryStatDto(
                row.CountryName ?? row.CountryCode ?? "Unknown",
                row.CountryCode ?? "??",
                row.Visitors,
                row.ActiveUsers,
                registrationsByCountry.GetValueOrDefault((row.CountryCode, row.CountryName))))
            .ToList();

        var deviceRows = await visits
            .Where(v => v.DeviceType != null)
            .GroupBy(v => v.DeviceType!)
            .Select(g => new { Label = g.Key, Count = g.Count() })
            .OrderByDescending(row => row.Count)
            .Take(10)
            .ToListAsync(cancellationToken);
        var browserRows = await visits
            .Where(v => v.Browser != null)
            .GroupBy(v => v.Browser!)
            .Select(g => new { Label = g.Key, Count = g.Count() })
            .OrderByDescending(row => row.Count)
            .Take(10)
            .ToListAsync(cancellationToken);
        var deviceDistribution = deviceRows.Select(row => new AdminChartPointDto(row.Label, row.Count)).ToList();
        var browserDistribution = browserRows.Select(row => new AdminChartPointDto(row.Label, row.Count)).ToList();

        IReadOnlyList<AdminLocationVisitDto> recentVisits = Array.Empty<AdminLocationVisitDto>();
        if (includeRecentVisits)
        {
            recentVisits = await visits
                .OrderByDescending(v => v.VisitedAt)
                .Take(60)
                .Select(v => new AdminLocationVisitDto(
                    v.CountryName ?? "Unknown",
                    v.CountryCode ?? "??",
                    v.City,
                    v.Path,
                    v.DeviceType ?? "Unknown",
                    v.Browser ?? "Unknown",
                    v.VisitedAt,
                    v.UserId != null))
                .ToListAsync(cancellationToken);
        }

        var visitorLabel = uniqueVisitors == 1 ? "unique visitor" : "unique visitors";
        var note = totalVisits == 0
            ? "No page visits have been recorded in this range yet. Open the app from a browser and refresh this page; new visits are geolocated asynchronously."
            : countries.Count == 0
                ? $"{totalVisits:N0} page visits were recorded, but no public IP could be geolocated yet. Local/private addresses are recorded as Local network, and unresolved addresses remain unknown."
                : $"Based on {totalVisits:N0} page visits from {uniqueVisitors:N0} {visitorLabel} (hashed IPs). Countries come from IP geolocation; local/private addresses are shown as Local network.";

        return new AdminAudienceDto(
            totalVisits,
            uniqueVisitors,
            countries,
            deviceDistribution,
            browserDistribution,
            recentVisits,
            note);
    }

}

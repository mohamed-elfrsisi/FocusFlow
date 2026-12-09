namespace FocusFlow.BLL.Services.Implementations.Administration;

internal static class AdminHelpers
{
    public static async Task<List<string>> ActiveRestrictionUserIdsAsync(
        IUnitOfWork uow,
        RestrictionType type,
        DateTime nowUtc,
        CancellationToken cancellationToken)
        => await uow.UserRestrictions.Query().AsNoTracking()
            .Where(r => r.IsActive
                && r.Type == type
                && (r.ExpiresAt == null || r.ExpiresAt > nowUtc))
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public static (int Page, int PageSize, int Skip) Paging(int page, int pageSize)
    {
        var safePage = page < 1 ? 1 : page;
        var safeSize = Math.Clamp(pageSize, 1, 100);
        return (safePage, safeSize, (safePage - 1) * safeSize);
    }

    public static int TotalPages(int total, int pageSize)
        => pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

    public static async Task<double> UserStudyMinutesAsync(
        IUnitOfWork uow,
        string userId,
        DateTime? fromUtc,
        DateTime? toUtc,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var query = uow.Participants.Query()
            .AsNoTracking()
            .Include(p => p.Session)
            .Where(p => p.UserId == userId);

        if (fromUtc.HasValue)
        {
            query = query.Where(p => p.Session.StartedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(p => p.Session.StartedAt < toUtc.Value);
        }

        var participants = await query.Select(p => new { p.JoinedAt, p.LeftAt, p.Session.EndedAt }).ToListAsync(cancellationToken);
        double minutes = 0;
        foreach (var participant in participants)
        {
            var end = participant.LeftAt ?? participant.EndedAt ?? nowUtc;
            if (end > participant.JoinedAt)
            {
                minutes += (end - participant.JoinedAt).TotalMinutes;
            }
        }

        return minutes;
    }

    public static async Task<double> TeamStudyMinutesAsync(
        IUnitOfWork uow,
        int teamId,
        DateTime? fromUtc,
        DateTime? toUtc,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var query = uow.Participants.Query()
            .AsNoTracking()
            .Include(p => p.Session)
            .Where(p => p.Session.TeamId == teamId);

        if (fromUtc.HasValue)
        {
            query = query.Where(p => p.Session.StartedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(p => p.Session.StartedAt < toUtc.Value);
        }

        var participants = await query.Select(p => new { p.JoinedAt, p.LeftAt, p.Session.EndedAt }).ToListAsync(cancellationToken);
        double minutes = 0;
        foreach (var participant in participants)
        {
            var end = participant.LeftAt ?? participant.EndedAt ?? nowUtc;
            if (end > participant.JoinedAt)
            {
                minutes += (end - participant.JoinedAt).TotalMinutes;
            }
        }

        return minutes;
    }

    public static DateTime DefaultFrom(DateTime nowUtc) => nowUtc.Date.AddDays(-13);

    public static IReadOnlyList<AdminChartPointDto> BuildDailySeries(
        DateTime fromUtc,
        DateTime toUtc,
        IEnumerable<DateTime> timestamps,
        string emptyLabel)
    {
        var start = fromUtc.Date;
        var end = toUtc.Date;
        if (end < start)
        {
            end = start;
        }

        var counts = timestamps
            .GroupBy(t => t.Date)
            .ToDictionary(g => g.Key, g => g.Count());

        var points = new List<AdminChartPointDto>();
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            points.Add(new AdminChartPointDto(day.ToString("MM/dd"), counts.GetValueOrDefault(day)));
        }

        if (points.Count == 0)
        {
            points.Add(new AdminChartPointDto(emptyLabel, 0));
        }

        return points;
    }
}

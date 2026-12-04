namespace FocusFlow.BLL.Services.Implementation;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly AppOptions _options;

    public DashboardService(IUnitOfWork uow, IClock clock, IOptions<AppOptions> options)
    {
        _uow = uow;
        _clock = clock;
        _options = options.Value;
    }

    /// <summary>
    /// Builds the dashboard data: goals, weekly chart, teams, library count and open tasks.
    /// </summary>
    public async Task<DashboardDto> GetDashboardAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var today = DateOnly.FromDateTime(_clock.UtcNow);
            var weekStart = GetWeekStart(today);
            var weekEnd = weekStart.AddDays(7);

            var todayStartUtc = ToUtc(today);
            var tomorrowStartUtc = ToUtc(today.AddDays(1));
            var weekStartUtc = ToUtc(weekStart);
            var weekEndUtc = ToUtc(weekEnd);

            var dailyDone = await _uow.Tasks.CountCompletedBetweenAsync(userId, todayStartUtc, tomorrowStartUtc, cancellationToken);
            var weeklyDone = await _uow.Tasks.CountCompletedBetweenAsync(userId, weekStartUtc, weekEndUtc, cancellationToken);
            var weekTasks = await _uow.Tasks.GetCompletedBetweenAsync(userId, weekStartUtc, weekEndUtc, cancellationToken);

            var dailyGoal = await _uow.Goals.GetAsync(userId, GoalType.Daily, cancellationToken);
            var weeklyGoal = await _uow.Goals.GetAsync(userId, GoalType.Weekly, cancellationToken);

            var counts = weekTasks
                .Where(t => t.CompletedAt.HasValue)
                .GroupBy(t => DateOnly.FromDateTime(t.CompletedAt!.Value))
                .ToDictionary(g => g.Key, g => g.Count());

            var chart = Enumerable.Range(0, 7)
                .Select(offset => weekStart.AddDays(offset))
                .Select(date => new ChartPointDto(date, counts.GetValueOrDefault(date)))
                .ToList();

            var memberships = await _uow.Teams.GetMembershipsForUserAsync(userId, cancellationToken);
            var teams = memberships
                .Select(m => new TeamProgressDto(m.TeamId, m.Team.TeamName, m.TotalCompleted))
                .ToList();

            var libraryCount = await _uow.Library.CountForUserAsync(userId, cancellationToken);
            var openTasksCount = await _uow.Tasks.CountOpenAsync(userId, cancellationToken);

            return new DashboardDto(
                new GoalsProgressDto(
                    new GoalProgressDto(dailyGoal?.TargetTasks ?? 0, dailyDone),
                    new GoalProgressDto(weeklyGoal?.TargetTasks ?? 0, weeklyDone)),
                chart,
                teams,
                libraryCount,
                openTasksCount);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private DateOnly GetWeekStart(DateOnly date)
    {
        if (!Enum.TryParse<DayOfWeek>(_options.WeekStartsOn, true, out var startDay))
        {
            startDay = DayOfWeek.Saturday;
        }

        var diff = ((int)date.DayOfWeek - (int)startDay + 7) % 7;
        return date.AddDays(-diff);
    }

    private static DateTime ToUtc(DateOnly date) => date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}

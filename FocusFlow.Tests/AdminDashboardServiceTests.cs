using FocusFlow.BLL.Services.Abstraction;
using FocusFlow.BLL.Services.Implementation;
using FocusFlow.DAL.Data;
using FocusFlow.DAL.Entities;
using FocusFlow.Tests.Infrastructure;
using Moq;

namespace FocusFlow.Tests;

[Collection(SqlServerCollection.Name)]
public class AdminDashboardServiceTests
{
    private readonly SqlServerFixture _fixture;

    public AdminDashboardServiceTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Overview_counts_only_users_with_an_active_unexpired_suspension()
    {
        var now = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
        await using var database = new TestDatabase(_fixture);
        await database.InitializeAsync();
        await using var context = database.CreateContext();

        SeedUsers(context, now);
        SeedSessions(context, now);
        await context.SaveChangesAsync();

        var uow = database.CreateUnitOfWork(context);
        var service = new AdminDashboardService(uow, new FixedClock(now));

        var overview = await service.GetOverviewAsync();

        Assert.Equal(8, overview.TotalUsers);
        Assert.Equal(3, overview.ActiveUsers);
        Assert.Equal(1, overview.BannedUsers);
        Assert.Equal(3, overview.SuspendedUsers);
        Assert.Equal(1, overview.ActiveSessions);
    }

    [Fact]
    public async Task Suspended_filter_uses_the_same_active_suspension_rule_as_the_overview_card()
    {
        var now = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
        await using var database = new TestDatabase(_fixture);
        await database.InitializeAsync();
        await using var context = database.CreateContext();

        SeedUsers(context, now);
        await context.SaveChangesAsync();

        var uow = database.CreateUnitOfWork(context);
        var dashboard = new AdminDashboardService(uow, new FixedClock(now));
        var users = new AdminUserService(uow, Mock.Of<IAuditLogWriter>(), new FixedClock(now));

        var overview = await dashboard.GetOverviewAsync();
        var suspended = await users.GetUsersAsync(null, null, "Suspended", null, 1, 50);

        Assert.Equal(overview.SuspendedUsers, suspended.Total);
        Assert.Equal(3, suspended.Items.Count);
        Assert.Equal(
            new[] { "suspended-future", "suspended-indefinite", "suspension-on-active" },
            suspended.Items.Select(i => i.UserId).OrderBy(id => id).ToArray());
    }

    private static void SeedUsers(FocusFlowDbContext context, DateTime now)
    {
        var admin = User("admin", "Admin", UserRole.Admin, true, now);
        var active = User("active-user", "Active User", UserRole.User, true, now);
        var suspendedFuture = User("suspended-future", "Suspended Future", UserRole.User, false, now);
        var suspendedIndefinite = User("suspended-indefinite", "Suspended Indefinite", UserRole.User, false, now);
        var expiredSuspension = User("expired-suspension", "Expired Suspension", UserRole.User, false, now);
        var inactiveNoRestriction = User("inactive-no-restriction", "Inactive No Restriction", UserRole.User, false, now);
        var banned = User("banned-user", "Banned User", UserRole.User, false, now);
        var suspensionOnActive = User("suspension-on-active", "Suspension On Active", UserRole.User, true, now);

        context.Users.AddRange(
            admin, active, suspendedFuture, suspendedIndefinite, expiredSuspension,
            inactiveNoRestriction, banned, suspensionOnActive);

        context.UserRestrictions.AddRange(
            Restriction(suspendedFuture.UserId, RestrictionType.Suspension, now, now.AddDays(7), admin.UserId),
            Restriction(suspendedIndefinite.UserId, RestrictionType.Suspension, now, null, admin.UserId),
            Restriction(expiredSuspension.UserId, RestrictionType.Suspension, now.AddDays(-10), now.AddDays(-1), admin.UserId),
            Restriction(banned.UserId, RestrictionType.Ban, now, null, admin.UserId),
            Restriction(suspensionOnActive.UserId, RestrictionType.Suspension, now, now.AddDays(3), admin.UserId));
    }

    private static void SeedSessions(FocusFlowDbContext context, DateTime now)
    {
        var live = Session("admin", now, SessionStatus.Active);
        var allLeft = Session("admin", now, SessionStatus.Active);
        var withoutParticipants = Session("admin", now, SessionStatus.Active);
        var closed = Session("admin", now, SessionStatus.Closed);

        context.FocusSessions.AddRange(live, allLeft, withoutParticipants, closed);
        context.SaveChanges();

        context.SessionParticipants.AddRange(
            Participant(live.SessionId, "active-user", now, null),
            Participant(allLeft.SessionId, "active-user", now, now.AddMinutes(10)),
            Participant(closed.SessionId, "active-user", now, null));
    }

    private static User User(string id, string name, UserRole role, bool active, DateTime now) => new()
    {
        UserId = id,
        FullName = name,
        Email = id + "@example.test",
        PasswordHash = "test-hash",
        Role = role,
        IsActive = active,
        EmailVerified = true,
        CreatedAt = now.AddDays(-1)
    };

    private static UserRestriction Restriction(
        string userId,
        RestrictionType type,
        DateTime issuedAt,
        DateTime? expiresAt,
        string adminId) => new()
    {
        UserId = userId,
        Type = type,
        Reason = "test",
        IssuedByUserId = adminId,
        IssuedAt = issuedAt,
        ExpiresAt = expiresAt,
        IsActive = true
    };

    private static FocusSession Session(string startedBy, DateTime now, SessionStatus status) => new()
    {
        StartedBy = startedBy,
        TimerMode = TimerMode.Normal,
        Status = status,
        CurrentPhase = SessionPhase.Focus,
        PhaseStartedAt = now.AddMinutes(-30),
        StartedAt = now.AddMinutes(-30),
        EndedAt = status == SessionStatus.Closed ? now.AddMinutes(-5) : null
    };

    private static SessionParticipant Participant(int sessionId, string userId, DateTime joinedAt, DateTime? leftAt) => new()
    {
        SessionId = sessionId,
        UserId = userId,
        JoinedAt = joinedAt,
        LeftAt = leftAt
    };
}

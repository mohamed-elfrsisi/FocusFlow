using FocusFlow.BLL.Helpers;

namespace FocusFlow.Tests;

public class AdminStatusTests
{
    [Fact]
    public void Active_user_without_ban_is_active()
        => Assert.Equal("Active", AdminStatus.Resolve(true, false));

    [Fact]
    public void Inactive_user_without_ban_is_suspended()
        => Assert.Equal("Suspended", AdminStatus.Resolve(false, false));

    [Fact]
    public void Active_ban_overrides_active_flag()
        => Assert.Equal("Banned", AdminStatus.Resolve(true, true));

    [Fact]
    public void Banned_user_is_banned_even_when_inactive()
        => Assert.Equal("Banned", AdminStatus.Resolve(false, true));
}

public class EnforcementPolicyTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(5, 6)]
    public void NextWarningNumber_increments_active_count(int active, int expected)
        => Assert.Equal(expected, EnforcementPolicy.NextWarningNumber(active));

    [Theory]
    [InlineData(3, false, 0, true)]
    [InlineData(4, false, 0, true)]
    [InlineData(2, true, 2, true)]
    [InlineData(2, false, 2, false)]
    [InlineData(1, true, 1, false)]
    [InlineData(1, false, 0, false)]
    public void ShouldBan_applies_warning_and_strike_thresholds(int warningNumber, bool isStrike, int activeStrikes, bool expected)
        => Assert.Equal(expected, EnforcementPolicy.ShouldBan(warningNumber, isStrike, activeStrikes));
}

public class OwnershipPolicyTests
{
    private sealed record Member(string UserId, bool Active);

    [Fact]
    public void Selects_first_eligible_member_in_supplied_order()
    {
        var members = new[]
        {
            new Member("b", true),
            new Member("a", true)
        };

        var selected = OwnershipPolicy.SelectEarliestEligible(members, m => m.UserId, m => m.Active, "owner");

        Assert.Equal("b", selected!.UserId);
    }

    [Fact]
    public void Skips_previous_owner_and_inactive_members()
    {
        var members = new[]
        {
            new Member("owner", true),
            new Member("inactive", false),
            new Member("next", true)
        };

        var selected = OwnershipPolicy.SelectEarliestEligible(members, m => m.UserId, m => m.Active, "owner");

        Assert.Equal("next", selected!.UserId);
    }

    [Fact]
    public void Returns_default_when_no_member_is_eligible()
    {
        var members = new[] { new Member("owner", true), new Member("inactive", false) };

        var selected = OwnershipPolicy.SelectEarliestEligible(members, m => m.UserId, m => m.Active, "owner");

        Assert.Null(selected);
    }

    [Fact]
    public void Null_exclusion_allows_all_eligible_members()
    {
        var members = new[] { new Member("first", true), new Member("second", true) };

        var selected = OwnershipPolicy.SelectEarliestEligible(members, m => m.UserId, m => m.Active, null);

        Assert.Equal("first", selected!.UserId);
    }
}

public class ReportReasonsTests
{
    [Fact]
    public void Message_and_team_reason_sets_are_non_empty_and_unique()
    {
        Assert.NotEmpty(ReportReasons.MessageReasons);
        Assert.NotEmpty(ReportReasons.TeamReasons);
        Assert.Equal(ReportReasons.MessageReasons.Count, ReportReasons.MessageReasons.Distinct().Count());
        Assert.Equal(ReportReasons.TeamReasons.Count, ReportReasons.TeamReasons.Distinct().Count());
    }
}

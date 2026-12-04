namespace FocusFlow.BLL.Helpers;

public static class AdminStatus
{
    public static string Resolve(bool isActive, bool hasActiveBan)
    {
        if (hasActiveBan)
        {
            return AccountStatusKind.Banned.ToString();
        }

        return isActive ? AccountStatusKind.Active.ToString() : AccountStatusKind.Suspended.ToString();
    }
}

public static class EnforcementPolicy
{
    public const int BanWarningThreshold = 3;
    public const int BanStrikeThreshold = 2;

    public static int NextWarningNumber(int activeWarnings) => activeWarnings + 1;

    public static bool ShouldBan(int warningNumber, bool isStrike, int activeStrikes)
        => warningNumber >= BanWarningThreshold || (isStrike && activeStrikes >= BanStrikeThreshold);
}

public static class OwnershipPolicy
{
    /// <summary>
    /// Selects the earliest-joined eligible active member, excluding the previous owner.
    /// This is the single source of truth for the owner-transfer-after-ban rule.
    /// </summary>
    public static T? SelectEarliestEligible<T>(
        IEnumerable<T> members,
        Func<T, string> getUserId,
        Func<T, bool> isEligible,
        string? excludeUserId)
    {
        return members
            .Where(m => excludeUserId is null || getUserId(m) != excludeUserId)
            .Where(isEligible)
            .FirstOrDefault();
    }
}

public static class ReportReasons
{
    public static readonly IReadOnlyList<string> MessageReasons = new[]
    {
        "Spam", "Harassment", "Bullying", "Hate Speech", "Inappropriate Content",
        "Malicious Links", "Threats", "Impersonation", "Other"
    };

    public static readonly IReadOnlyList<string> TeamReasons = new[]
    {
        "Team Spam", "Harassment", "Abuse", "Malicious Activities",
        "Inappropriate Team Usage", "Other"
    };
}

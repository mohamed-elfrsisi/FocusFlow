namespace FocusFlow.BLL.Policies;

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

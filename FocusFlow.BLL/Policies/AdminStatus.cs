namespace FocusFlow.BLL.Policies;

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

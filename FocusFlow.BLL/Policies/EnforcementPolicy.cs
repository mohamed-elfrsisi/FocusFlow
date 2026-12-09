namespace FocusFlow.BLL.Policies;

public static class EnforcementPolicy
{
    public const int BanWarningThreshold = 3;
    public const int BanStrikeThreshold = 2;

    public static int NextWarningNumber(int activeWarnings) => activeWarnings + 1;

    public static bool ShouldBan(int warningNumber, bool isStrike, int activeStrikes)
        => warningNumber >= BanWarningThreshold || (isStrike && activeStrikes >= BanStrikeThreshold);
}

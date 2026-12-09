namespace FocusFlow.BLL.Policies;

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

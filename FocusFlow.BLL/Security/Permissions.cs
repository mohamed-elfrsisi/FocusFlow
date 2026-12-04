namespace FocusFlow.BLL.Security;

/// <summary>
/// Names of every administrative permission. Each one is registered as an ASP.NET Core authorization
/// policy with the same name, so controllers can use <c>[Authorize(Policy = Permissions.ViewUsers)]</c>.
/// </summary>
public static class Permissions
{
    // User management
    public const string ViewUsers = "ViewUsers";
    public const string CreateUsers = "CreateUsers";
    public const string UpdateUsers = "UpdateUsers";
    public const string DeleteUsers = "DeleteUsers";
    public const string SuspendUsers = "SuspendUsers";
    public const string BanUsers = "BanUsers";
    public const string RestoreUsers = "RestoreUsers";
    public const string ManageUserRoles = "ManageUserRoles";

    // Team management
    public const string ViewTeams = "ViewTeams";
    public const string CreateTeams = "CreateTeams";
    public const string UpdateTeams = "UpdateTeams";
    public const string DeleteTeams = "DeleteTeams";
    public const string ManageTeamMembers = "ManageTeamMembers";
    public const string LockTeams = "LockTeams";
    public const string UnlockTeams = "UnlockTeams";
    public const string TransferOwnership = "TransferOwnership";

    // Moderation
    public const string ViewReports = "ViewReports";
    public const string ReviewMessageReports = "ReviewMessageReports";
    public const string ReviewTeamReports = "ReviewTeamReports";
    public const string ViewReportedMessageContext = "ViewReportedMessageContext";
    public const string IssueWarnings = "IssueWarnings";
    public const string IssueStrikes = "IssueStrikes";
    public const string SuspendAccounts = "SuspendAccounts";
    public const string BanAccounts = "BanAccounts";
    public const string ReviewAppeals = "ReviewAppeals";
    public const string ModerateContent = "ModerateContent";
    public const string ManageReports = "ManageReports";
    public const string ManageWarnings = "ManageWarnings";
    public const string ManageRestrictions = "ManageRestrictions";
    public const string ManageAppeals = "ManageAppeals";

    // Analytics
    public const string ViewDashboard = "ViewDashboard";
    public const string ViewUserAnalytics = "ViewUserAnalytics";
    public const string ViewTeamAnalytics = "ViewTeamAnalytics";
    public const string ViewGlobalAnalytics = "ViewGlobalAnalytics";
    public const string ViewGeographicAnalytics = "ViewGeographicAnalytics";
    public const string ViewPerformanceAnalytics = "ViewPerformanceAnalytics";

    // Administration
    public const string ViewAuditLogs = "ViewAuditLogs";
    public const string ManagePlatformSettings = "ManagePlatformSettings";

    public static readonly IReadOnlyList<string> All = new[]
    {
        ViewUsers, CreateUsers, UpdateUsers, DeleteUsers, SuspendUsers, BanUsers, RestoreUsers, ManageUserRoles,
        ViewTeams, CreateTeams, UpdateTeams, DeleteTeams, ManageTeamMembers, LockTeams, UnlockTeams, TransferOwnership,
        ViewReports, ReviewMessageReports, ReviewTeamReports, ViewReportedMessageContext,
        IssueWarnings, IssueStrikes, SuspendAccounts, BanAccounts, ReviewAppeals,
        ModerateContent, ManageReports, ManageWarnings, ManageRestrictions, ManageAppeals,
        ViewDashboard, ViewUserAnalytics, ViewTeamAnalytics, ViewGlobalAnalytics, ViewGeographicAnalytics, ViewPerformanceAnalytics,
        ViewAuditLogs, ManagePlatformSettings
    };
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string User = "User";
}

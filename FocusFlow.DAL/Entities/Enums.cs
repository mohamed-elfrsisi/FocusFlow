namespace FocusFlow.DAL.Entities;

public enum TaskPriority
{
    High,
    Medium,
    Low
}

public enum GoalType
{
    Daily,
    Weekly
}

public enum StudyMode
{
    Pomodoro,
    Normal
}

public enum AccessMode
{
    Open,
    Closed
}

public enum TeamRole
{
    Owner,
    Member
}

public enum InvitationSource
{
    Search,
    Link
}

public enum InvitationStatus
{
    Pending,
    Accepted,
    Rejected
}

public enum TimerMode
{
    Pomodoro,
    Normal
}

public enum SessionStatus
{
    Active,
    Closed
}

public enum SessionPhase
{
    Focus,
    Break,
    LongBreak
}

public enum TokenType
{
    Verify,
    Reset
}

public enum NotificationType
{
    SessionStarted,
    JoinRequest,
    RequestAccepted,
    RequestRejected,
    Announcement
}

public enum UserRole
{
    User,
    Admin
}

public enum AuthEventType
{
    LoginSuccess,
    LoginFailed,
    PasswordResetRequested,
    PasswordResetCompleted,
    OAuthSuccess,
    OAuthFailure
}

public enum ReportStatus
{
    Pending,
    UnderReview,
    Resolved,
    Dismissed,
    Escalated,
    Open
}

public enum ReportTargetType
{
    Message,
    Team
}

public enum ViolationType
{
    Spam,
    Harassment,
    Bullying,
    HateSpeech,
    InappropriateContent,
    MaliciousLinks,
    Threats,
    Impersonation,
    Other
}

public enum ModerationCaseStatus
{
    Open,
    UnderReview,
    Resolved,
    Dismissed,
    Escalated
}

public enum WarningStatus
{
    Active,
    Cancelled,
    Reversed
}

public enum RestrictionType
{
    Suspension,
    Ban
}

public enum AppealStatus
{
    Pending,
    UnderReview,
    Approved,
    Rejected
}

public enum AccountStatusKind
{
    Active,
    Suspended,
    Banned
}

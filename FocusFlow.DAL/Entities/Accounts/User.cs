namespace FocusFlow.DAL.Entities.Accounts;

public class User
{
    public string UserId { get; set; } = Guid.NewGuid().ToString();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public DateTime? LastActiveAt { get; set; }
    public string? ProfileImage { get; set; }
    /// <summary>Cover banner shown behind the avatar on the profile card. Null falls back to a generated banner.</summary>
    public string? CoverImage { get; set; }
    /// <summary>Short self-description shown on the profile card.</summary>
    public string? Bio { get; set; }
    public bool EmailNotificationsEnabled { get; set; } = true;
    public string? Nickname { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<UserToken> Tokens { get; set; } = new List<UserToken>();
    public ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    public ICollection<Goal> Goals { get; set; } = new List<Goal>();
    public ICollection<LibraryItem> LibraryItems { get; set; } = new List<LibraryItem>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<TeamMember> TeamMemberships { get; set; } = new List<TeamMember>();
    public ICollection<Team> OwnedTeams { get; set; } = new List<Team>();
    public ICollection<TeamMessage> TeamMessages { get; set; } = new List<TeamMessage>();
    public ICollection<SessionParticipant> SessionParticipations { get; set; } = new List<SessionParticipant>();
    public ICollection<FocusSession> StartedSessions { get; set; } = new List<FocusSession>();
    public ICollection<Report> SubmittedReports { get; set; } = new List<Report>();
    public ICollection<Report> ReportedIn { get; set; } = new List<Report>();
    public ICollection<ModerationCase> ModerationCases { get; set; } = new List<ModerationCase>();
    public ICollection<UserWarning> Warnings { get; set; } = new List<UserWarning>();
    public ICollection<UserRestriction> Restrictions { get; set; } = new List<UserRestriction>();
    public ICollection<ModerationAppeal> Appeals { get; set; } = new List<ModerationAppeal>();
}

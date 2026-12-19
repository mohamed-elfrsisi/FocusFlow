namespace FocusFlow.DAL.Persistence;

public class FocusFlowDbContext : DbContext
{
    public FocusFlowDbContext(DbContextOptions<FocusFlowDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<LibraryItem> LibraryItems => Set<LibraryItem>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<TeamInvitation> TeamInvitations => Set<TeamInvitation>();
    public DbSet<TeamTask> TeamTasks => Set<TeamTask>();
    public DbSet<TeamMessage> TeamMessages => Set<TeamMessage>();
    public DbSet<FocusSession> FocusSessions => Set<FocusSession>();
    public DbSet<SessionParticipant> SessionParticipants => Set<SessionParticipant>();
    public DbSet<SessionTask> SessionTasks => Set<SessionTask>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<EmailLog> EmailLogs => Set<EmailLog>();
    public DbSet<AuthEvent> AuthEvents => Set<AuthEvent>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ModerationCase> ModerationCases => Set<ModerationCase>();
    public DbSet<UserWarning> UserWarnings => Set<UserWarning>();
    public DbSet<UserRestriction> UserRestrictions => Set<UserRestriction>();
    public DbSet<ModerationAppeal> ModerationAppeals => Set<ModerationAppeal>();
    public DbSet<MessageInspection> MessageInspections => Set<MessageInspection>();
    public DbSet<PageVisit> PageVisits => Set<PageVisit>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();
    public DbSet<ChannelCategory> ChannelCategories => Set<ChannelCategory>();
    public DbSet<TeamChannel> TeamChannels => Set<TeamChannel>();
    public DbSet<ChannelThread> ChannelThreads => Set<ChannelThread>();
    public DbSet<ChannelMessage> ChannelMessages => Set<ChannelMessage>();
    public DbSet<MessageReaction> MessageReactions => Set<MessageReaction>();
    public DbSet<DirectConversation> DirectConversations => Set<DirectConversation>();
    public DbSet<DirectMessage> DirectMessages => Set<DirectMessage>();
    public DbSet<DirectMessageReaction> DirectMessageReactions => Set<DirectMessageReaction>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<UserNote> UserNotes => Set<UserNote>();
    public DbSet<SpamIncident> SpamIncidents => Set<SpamIncident>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FocusFlowDbContext).Assembly);
    }
}

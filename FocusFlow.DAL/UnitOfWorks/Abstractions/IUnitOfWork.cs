namespace FocusFlow.DAL.UnitOfWorks.Abstractions;

public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IUserTokenRepository UserTokens { get; }
    IGenericRepository<ExternalLogin> ExternalLogins { get; }
    ITaskRepository Tasks { get; }
    IGoalRepository Goals { get; }
    ILibraryRepository Library { get; }
    ITeamRepository Teams { get; }
    ISessionRepository Sessions { get; }
    INotificationRepository Notifications { get; }
    IGenericRepository<SessionParticipant> Participants { get; }
    IGenericRepository<SessionTask> SessionTasks { get; }
    IGenericRepository<TeamMember> TeamMembers { get; }
    IGenericRepository<TeamInvitation> TeamInvitations { get; }
    IGenericRepository<TeamMessage> TeamMessages { get; }
    IGenericRepository<TeamTask> TeamTasks { get; }
    IGenericRepository<AuditLog> AuditLogs { get; }
    IGenericRepository<EmailLog> EmailLogs { get; }
    IGenericRepository<AuthEvent> AuthEvents { get; }
    IGenericRepository<Report> Reports { get; }
    IGenericRepository<ModerationCase> ModerationCases { get; }
    IGenericRepository<UserWarning> UserWarnings { get; }
    IGenericRepository<UserRestriction> UserRestrictions { get; }
    IGenericRepository<ModerationAppeal> ModerationAppeals { get; }
    IGenericRepository<MessageInspection> MessageInspections { get; }
    IGenericRepository<PageVisit> PageVisits { get; }
    IGenericRepository<PlatformSetting> PlatformSettings { get; }
    IChannelRepository Channels { get; }
    IChannelMessageRepository ChannelMessages { get; }
    IGenericRepository<ChannelCategory> ChannelCategories { get; }
    IGenericRepository<ChannelThread> ChannelThreads { get; }
    IGenericRepository<MessageReaction> MessageReactions { get; }
    IGenericRepository<SpamIncident> SpamIncidents { get; }
    IGenericRepository<DirectConversation> DirectConversations { get; }
    IDirectMessageRepository DirectMessages { get; }
    IGenericRepository<DirectMessageReaction> DirectMessageReactions { get; }
    IFriendshipRepository Friendships { get; }
    IGenericRepository<UserBlock> UserBlocks { get; }
    IGenericRepository<UserNote> UserNotes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);
}

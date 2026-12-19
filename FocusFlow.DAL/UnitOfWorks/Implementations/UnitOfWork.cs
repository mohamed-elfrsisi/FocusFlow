using Microsoft.EntityFrameworkCore.Storage;

namespace FocusFlow.DAL.UnitOfWorks.Implementations;

public class UnitOfWork : IUnitOfWork
{
    private readonly FocusFlowDbContext _context;

    public UnitOfWork(
        FocusFlowDbContext context,
        IUserRepository users,
        IUserTokenRepository userTokens,
        IGenericRepository<ExternalLogin> externalLogins,
        ITaskRepository tasks,
        IGoalRepository goals,
        ILibraryRepository library,
        ITeamRepository teams,
        ISessionRepository sessions,
        INotificationRepository notifications,
        IGenericRepository<SessionParticipant> participants,
        IGenericRepository<SessionTask> sessionTasks,
        IGenericRepository<TeamMember> teamMembers,
        IGenericRepository<TeamInvitation> teamInvitations,
        IGenericRepository<TeamMessage> teamMessages,
        IGenericRepository<TeamTask> teamTasks,
        IGenericRepository<AuditLog> auditLogs,
        IGenericRepository<EmailLog> emailLogs,
        IGenericRepository<AuthEvent> authEvents,
        IGenericRepository<Report> reports,
        IGenericRepository<ModerationCase> moderationCases,
        IGenericRepository<UserWarning> userWarnings,
        IGenericRepository<UserRestriction> userRestrictions,
        IGenericRepository<ModerationAppeal> moderationAppeals,
        IGenericRepository<MessageInspection> messageInspections,
        IGenericRepository<PageVisit> pageVisits,
        IGenericRepository<PlatformSetting> platformSettings,
        IChannelRepository channels,
        IChannelMessageRepository channelMessages,
        IGenericRepository<ChannelCategory> channelCategories,
        IGenericRepository<ChannelThread> channelThreads,
        IGenericRepository<MessageReaction> messageReactions,
        IGenericRepository<SpamIncident> spamIncidents,
        IGenericRepository<DirectConversation> directConversations,
        IDirectMessageRepository directMessages,
        IGenericRepository<DirectMessageReaction> directMessageReactions,
        IFriendshipRepository friendships,
        IGenericRepository<UserBlock> userBlocks,
        IGenericRepository<UserNote> userNotes)
    {
        _context = context;
        Users = users;
        UserTokens = userTokens;
        ExternalLogins = externalLogins;
        Tasks = tasks;
        Goals = goals;
        Library = library;
        Teams = teams;
        Sessions = sessions;
        Notifications = notifications;
        Participants = participants;
        SessionTasks = sessionTasks;
        TeamMembers = teamMembers;
        TeamInvitations = teamInvitations;
        TeamMessages = teamMessages;
        TeamTasks = teamTasks;
        AuditLogs = auditLogs;
        EmailLogs = emailLogs;
        AuthEvents = authEvents;
        Reports = reports;
        ModerationCases = moderationCases;
        UserWarnings = userWarnings;
        UserRestrictions = userRestrictions;
        ModerationAppeals = moderationAppeals;
        MessageInspections = messageInspections;
        PageVisits = pageVisits;
        PlatformSettings = platformSettings;
        Channels = channels;
        ChannelMessages = channelMessages;
        ChannelCategories = channelCategories;
        ChannelThreads = channelThreads;
        MessageReactions = messageReactions;
        SpamIncidents = spamIncidents;
        DirectConversations = directConversations;
        DirectMessages = directMessages;
        DirectMessageReactions = directMessageReactions;
        Friendships = friendships;
        UserBlocks = userBlocks;
        UserNotes = userNotes;
    }

    public IUserRepository Users { get; }
    public IUserTokenRepository UserTokens { get; }
    public IGenericRepository<ExternalLogin> ExternalLogins { get; }
    public ITaskRepository Tasks { get; }
    public IGoalRepository Goals { get; }
    public ILibraryRepository Library { get; }
    public ITeamRepository Teams { get; }
    public ISessionRepository Sessions { get; }
    public INotificationRepository Notifications { get; }
    public IGenericRepository<SessionParticipant> Participants { get; }
    public IGenericRepository<SessionTask> SessionTasks { get; }
    public IGenericRepository<TeamMember> TeamMembers { get; }
    public IGenericRepository<TeamInvitation> TeamInvitations { get; }
    public IGenericRepository<TeamMessage> TeamMessages { get; }
    public IGenericRepository<TeamTask> TeamTasks { get; }
    public IGenericRepository<AuditLog> AuditLogs { get; }
    public IGenericRepository<EmailLog> EmailLogs { get; }
    public IGenericRepository<AuthEvent> AuthEvents { get; }
    public IGenericRepository<Report> Reports { get; }
    public IGenericRepository<ModerationCase> ModerationCases { get; }
    public IGenericRepository<UserWarning> UserWarnings { get; }
    public IGenericRepository<UserRestriction> UserRestrictions { get; }
    public IGenericRepository<ModerationAppeal> ModerationAppeals { get; }
    public IGenericRepository<MessageInspection> MessageInspections { get; }
    public IGenericRepository<PageVisit> PageVisits { get; }
    public IGenericRepository<PlatformSetting> PlatformSettings { get; }
    public IChannelRepository Channels { get; }
    public IChannelMessageRepository ChannelMessages { get; }
    public IGenericRepository<ChannelCategory> ChannelCategories { get; }
    public IGenericRepository<ChannelThread> ChannelThreads { get; }
    public IGenericRepository<MessageReaction> MessageReactions { get; }
    public IGenericRepository<SpamIncident> SpamIncidents { get; }
    public IGenericRepository<DirectConversation> DirectConversations { get; }
    public IDirectMessageRepository DirectMessages { get; }
    public IGenericRepository<DirectMessageReaction> DirectMessageReactions { get; }
    public IFriendshipRepository Friendships { get; }
    public IGenericRepository<UserBlock> UserBlocks { get; }
    public IGenericRepository<UserNote> UserNotes { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(transaction);
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async ct =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            await action(ct);
            await transaction.CommitAsync(ct);
        }, cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            var result = await action(ct);
            await transaction.CommitAsync(ct);
            return result;
        }, cancellationToken);
    }

    private sealed class UnitOfWorkTransaction : IUnitOfWorkTransaction
    {
        private readonly IDbContextTransaction _transaction;
        private bool _completed;

        public UnitOfWorkTransaction(IDbContextTransaction transaction)
        {
            _transaction = transaction;
        }

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            await _transaction.CommitAsync(cancellationToken);
            _completed = true;
        }

        public async Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            await _transaction.RollbackAsync(cancellationToken);
            _completed = true;
        }

        public async ValueTask DisposeAsync()
        {
            if (!_completed)
            {
                await _transaction.RollbackAsync();
            }

            await _transaction.DisposeAsync();
        }
    }
}

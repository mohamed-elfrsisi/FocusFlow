using FocusFlow.DAL.UnitOfWork.Abstraction;
using Microsoft.EntityFrameworkCore.Storage;

namespace FocusFlow.DAL.UnitOfWork.Implementation;

public class UnitOfWork : IUnitOfWork
{
    private readonly FocusFlowDbContext _context;

    public UnitOfWork(
        FocusFlowDbContext context,
        IUserRepository users,
        IUserTokenRepository userTokens,
        IGenericRepository<Entities.ExternalLogin> externalLogins,
        ITaskRepository tasks,
        IGoalRepository goals,
        ILibraryRepository library,
        ITeamRepository teams,
        ISessionRepository sessions,
        INotificationRepository notifications,
        IGenericRepository<Entities.SessionParticipant> participants,
        IGenericRepository<Entities.SessionTask> sessionTasks,
        IGenericRepository<Entities.TeamMember> teamMembers,
        IGenericRepository<Entities.TeamInvitation> teamInvitations,
        IGenericRepository<Entities.TeamMessage> teamMessages,
        IGenericRepository<Entities.TeamTask> teamTasks,
        IGenericRepository<Entities.AuditLog> auditLogs,
        IGenericRepository<Entities.EmailLog> emailLogs,
        IGenericRepository<Entities.AuthEvent> authEvents,
        IGenericRepository<Entities.Report> reports,
        IGenericRepository<Entities.ModerationCase> moderationCases,
        IGenericRepository<Entities.UserWarning> userWarnings,
        IGenericRepository<Entities.UserRestriction> userRestrictions,
        IGenericRepository<Entities.ModerationAppeal> moderationAppeals,
        IGenericRepository<Entities.MessageInspection> messageInspections,
        IGenericRepository<Entities.PageVisit> pageVisits)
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
    }

    public IUserRepository Users { get; }
    public IUserTokenRepository UserTokens { get; }
    public IGenericRepository<Entities.ExternalLogin> ExternalLogins { get; }
    public ITaskRepository Tasks { get; }
    public IGoalRepository Goals { get; }
    public ILibraryRepository Library { get; }
    public ITeamRepository Teams { get; }
    public ISessionRepository Sessions { get; }
    public INotificationRepository Notifications { get; }
    public IGenericRepository<Entities.SessionParticipant> Participants { get; }
    public IGenericRepository<Entities.SessionTask> SessionTasks { get; }
    public IGenericRepository<Entities.TeamMember> TeamMembers { get; }
    public IGenericRepository<Entities.TeamInvitation> TeamInvitations { get; }
    public IGenericRepository<Entities.TeamMessage> TeamMessages { get; }
    public IGenericRepository<Entities.TeamTask> TeamTasks { get; }
    public IGenericRepository<Entities.AuditLog> AuditLogs { get; }
    public IGenericRepository<Entities.EmailLog> EmailLogs { get; }
    public IGenericRepository<Entities.AuthEvent> AuthEvents { get; }
    public IGenericRepository<Entities.Report> Reports { get; }
    public IGenericRepository<Entities.ModerationCase> ModerationCases { get; }
    public IGenericRepository<Entities.UserWarning> UserWarnings { get; }
    public IGenericRepository<Entities.UserRestriction> UserRestrictions { get; }
    public IGenericRepository<Entities.ModerationAppeal> ModerationAppeals { get; }
    public IGenericRepository<Entities.MessageInspection> MessageInspections { get; }
    public IGenericRepository<Entities.PageVisit> PageVisits { get; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => _context.SaveChangesAsync(cancellationToken);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(transaction);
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

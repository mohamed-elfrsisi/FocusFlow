namespace FocusFlow.DAL.UnitOfWork.Abstraction;

public interface IUnitOfWork
{
    IUserRepository Users { get; }
    IUserTokenRepository UserTokens { get; }
    IGenericRepository<Entities.ExternalLogin> ExternalLogins { get; }
    ITaskRepository Tasks { get; }
    IGoalRepository Goals { get; }
    ILibraryRepository Library { get; }
    ITeamRepository Teams { get; }
    ISessionRepository Sessions { get; }
    INotificationRepository Notifications { get; }
    IGenericRepository<Entities.SessionParticipant> Participants { get; }
    IGenericRepository<Entities.SessionTask> SessionTasks { get; }
    IGenericRepository<Entities.TeamMember> TeamMembers { get; }
    IGenericRepository<Entities.TeamInvitation> TeamInvitations { get; }
    IGenericRepository<Entities.TeamMessage> TeamMessages { get; }
    IGenericRepository<Entities.TeamTask> TeamTasks { get; }
    IGenericRepository<Entities.AuditLog> AuditLogs { get; }
    IGenericRepository<Entities.EmailLog> EmailLogs { get; }
    IGenericRepository<Entities.AuthEvent> AuthEvents { get; }
    IGenericRepository<Entities.Report> Reports { get; }
    IGenericRepository<Entities.ModerationCase> ModerationCases { get; }
    IGenericRepository<Entities.UserWarning> UserWarnings { get; }
    IGenericRepository<Entities.UserRestriction> UserRestrictions { get; }
    IGenericRepository<Entities.ModerationAppeal> ModerationAppeals { get; }
    IGenericRepository<Entities.MessageInspection> MessageInspections { get; }
    IGenericRepository<Entities.PageVisit> PageVisits { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}

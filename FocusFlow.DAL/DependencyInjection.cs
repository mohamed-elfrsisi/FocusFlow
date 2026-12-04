using FocusFlow.DAL.UnitOfWork.Abstraction;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UnitOfWorkImpl = FocusFlow.DAL.UnitOfWork.Implementation.UnitOfWork;

namespace FocusFlow.DAL;

public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        services.AddDbContext<FocusFlowDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(FocusFlowDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
                sql.CommandTimeout(60);
            }));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserTokenRepository, UserTokenRepository>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.ExternalLogin>, GenericRepository<FocusFlow.DAL.Entities.ExternalLogin>>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IGoalRepository, GoalRepository>();
        services.AddScoped<ILibraryRepository, LibraryRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.SessionParticipant>, GenericRepository<FocusFlow.DAL.Entities.SessionParticipant>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.SessionTask>, GenericRepository<FocusFlow.DAL.Entities.SessionTask>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamMember>, GenericRepository<FocusFlow.DAL.Entities.TeamMember>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamInvitation>, GenericRepository<FocusFlow.DAL.Entities.TeamInvitation>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamMessage>, GenericRepository<FocusFlow.DAL.Entities.TeamMessage>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.TeamTask>, GenericRepository<FocusFlow.DAL.Entities.TeamTask>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.AuditLog>, GenericRepository<FocusFlow.DAL.Entities.AuditLog>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.EmailLog>, GenericRepository<FocusFlow.DAL.Entities.EmailLog>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.AuthEvent>, GenericRepository<FocusFlow.DAL.Entities.AuthEvent>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.Report>, GenericRepository<FocusFlow.DAL.Entities.Report>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.ModerationCase>, GenericRepository<FocusFlow.DAL.Entities.ModerationCase>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.UserWarning>, GenericRepository<FocusFlow.DAL.Entities.UserWarning>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.UserRestriction>, GenericRepository<FocusFlow.DAL.Entities.UserRestriction>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.ModerationAppeal>, GenericRepository<FocusFlow.DAL.Entities.ModerationAppeal>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.MessageInspection>, GenericRepository<FocusFlow.DAL.Entities.MessageInspection>>();
        services.AddScoped<IGenericRepository<FocusFlow.DAL.Entities.PageVisit>, GenericRepository<FocusFlow.DAL.Entities.PageVisit>>();
        services.AddScoped<IUnitOfWork, UnitOfWorkImpl>();

        return services;
    }
}

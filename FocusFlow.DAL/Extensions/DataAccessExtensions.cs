using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FocusFlow.DAL.Extensions;

public static class DataAccessExtensions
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
        services.AddScoped<IGenericRepository<ExternalLogin>, GenericRepository<ExternalLogin>>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IGoalRepository, GoalRepository>();
        services.AddScoped<ILibraryRepository, LibraryRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IGenericRepository<SessionParticipant>, GenericRepository<SessionParticipant>>();
        services.AddScoped<IGenericRepository<SessionTask>, GenericRepository<SessionTask>>();
        services.AddScoped<IGenericRepository<TeamMember>, GenericRepository<TeamMember>>();
        services.AddScoped<IGenericRepository<TeamInvitation>, GenericRepository<TeamInvitation>>();
        services.AddScoped<IGenericRepository<TeamMessage>, GenericRepository<TeamMessage>>();
        services.AddScoped<IGenericRepository<TeamTask>, GenericRepository<TeamTask>>();
        services.AddScoped<IGenericRepository<AuditLog>, GenericRepository<AuditLog>>();
        services.AddScoped<IGenericRepository<EmailLog>, GenericRepository<EmailLog>>();
        services.AddScoped<IGenericRepository<AuthEvent>, GenericRepository<AuthEvent>>();
        services.AddScoped<IGenericRepository<Report>, GenericRepository<Report>>();
        services.AddScoped<IGenericRepository<ModerationCase>, GenericRepository<ModerationCase>>();
        services.AddScoped<IGenericRepository<UserWarning>, GenericRepository<UserWarning>>();
        services.AddScoped<IGenericRepository<UserRestriction>, GenericRepository<UserRestriction>>();
        services.AddScoped<IGenericRepository<ModerationAppeal>, GenericRepository<ModerationAppeal>>();
        services.AddScoped<IGenericRepository<MessageInspection>, GenericRepository<MessageInspection>>();
        services.AddScoped<IGenericRepository<PageVisit>, GenericRepository<PageVisit>>();
        services.AddScoped<IGenericRepository<PlatformSetting>, GenericRepository<PlatformSetting>>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IChannelMessageRepository, ChannelMessageRepository>();
        services.AddScoped<IGenericRepository<ChannelCategory>, GenericRepository<ChannelCategory>>();
        services.AddScoped<IGenericRepository<ChannelThread>, GenericRepository<ChannelThread>>();
        services.AddScoped<IGenericRepository<MessageReaction>, GenericRepository<MessageReaction>>();
        services.AddScoped<IGenericRepository<SpamIncident>, GenericRepository<SpamIncident>>();
        services.AddScoped<IGenericRepository<DirectConversation>, GenericRepository<DirectConversation>>();
        services.AddScoped<IDirectMessageRepository, DirectMessageRepository>();
        services.AddScoped<IGenericRepository<DirectMessageReaction>, GenericRepository<DirectMessageReaction>>();
        services.AddScoped<IFriendshipRepository, FriendshipRepository>();
        services.AddScoped<IGenericRepository<UserBlock>, GenericRepository<UserBlock>>();
        services.AddScoped<IGenericRepository<UserNote>, GenericRepository<UserNote>>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}

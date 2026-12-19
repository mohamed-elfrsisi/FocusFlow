using Microsoft.Extensions.Configuration;

namespace FocusFlow.BLL.Extensions;

public static class BusinessLayerExtensions
{
    public static IServiceCollection AddBusinessLayer(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        string contentRootPath)
    {
        services.AddDataAccess(configuration);

        var storageRoot = configuration["Uploads:Root"] ?? "uploads";
        var storagePath = Path.IsPathRooted(storageRoot)
            ? storageRoot
            : Path.Combine(contentRootPath, storageRoot);
        storagePath = Path.GetFullPath(storagePath);
        Directory.CreateDirectory(storagePath);

        var jwtKey = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("Jwt:Key must be configured with at least 32 characters.");
            }

            var keyFile = Path.Combine(storagePath, ".dev-jwt-key");
            jwtKey = File.Exists(keyFile)
                ? File.ReadAllText(keyFile).Trim()
                : Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            File.WriteAllText(keyFile, jwtKey);
            configuration["Jwt:Key"] = jwtKey;
        }

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
        services.Configure<AppOptions>(configuration.GetSection("App"));
        services.Configure<PomodoroOptions>(configuration.GetSection("App:DefaultPomodoro"));
        services.Configure<OAuthOptions>(configuration.GetSection("OAuth"));
        services.Configure<AdminOptions>(configuration.GetSection("Admin"));
        services.Configure<AiOptions>(configuration.GetSection("Ai"));
        services.Configure<FileStorageOptions>(options => options.RootPath = storagePath);

        services.AddSingleton<IClock, Clock>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IEmailQueue, EmailQueue>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddSingleton<IFileStorage, FileStorage>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOAuthService, OAuthService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IGoalService, GoalService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IAuditLogWriter, AuditLogWriter>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IAdminTeamService, AdminTeamService>();
        services.AddScoped<IAdminModerationService, AdminModerationService>();
        services.AddScoped<IAdminAnalyticsService, AdminAnalyticsService>();
        services.AddScoped<IAdminPerformanceService, AdminPerformanceService>();
        services.AddScoped<IPlatformSettingsService, PlatformSettingsService>();
        services.AddSingleton<IRequestMetricsCollector, RequestMetricsCollector>();
        services.AddSingleton<IAiQuotaService, AiQuotaService>();
        services.AddScoped<IAiAssistantService, AiAssistantService>();
        services.AddSingleton<IFileTextExtractor, FileTextExtractor>();
        services.AddScoped<ILibraryChatService, LibraryChatService>();

        services.Configure<CommunityOptions>(configuration.GetSection("Community"));
        services.AddSingleton<IPresenceTracker, PresenceTracker>();
        services.AddSingleton<IVoiceChannelTracker, VoiceChannelTracker>();
        services.AddScoped<ITeamAccessGuard, TeamAccessGuard>();
        services.AddScoped<IChannelService, ChannelService>();
        services.AddScoped<IChannelMessageService, ChannelMessageService>();
        services.AddScoped<IThreadService, ThreadService>();
        services.AddScoped<IReactionService, ReactionService>();
        services.AddScoped<ISpamGuard, SpamGuard>();
        services.AddScoped<ISpamLogService, SpamLogService>();
        services.AddScoped<IPresenceService, PresenceService>();
        services.AddScoped<INicknameService, NicknameService>();
        services.AddScoped<IFriendService, FriendService>();
        services.AddScoped<IDirectMessageService, DirectMessageService>();
        services.AddScoped<ICommunityCleanupService, CommunityCleanupService>();

        services.AddHostedService<EmailBackgroundService>();
        services.AddHostedService<SessionTimerBackgroundService>();

        return services;
    }
}

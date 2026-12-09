namespace FocusFlow.BLL.Services.Implementations.Platform;

public class PlatformSettingsService : IPlatformSettingsService
{
    private const string KeyAdminTheme = "AdminTheme";
    private const string KeyWeekStartsOn = "WeekStartsOn";
    private const string KeyMaxUploadMb = "MaxUploadMb";
    private const string KeyDefaultFocusMinutes = "DefaultFocusMinutes";
    private const string KeyDefaultBreakMinutes = "DefaultBreakMinutes";
    private const string KeyDefaultLongBreakMinutes = "DefaultLongBreakMinutes";
    private const string KeyAllowPublicRegistration = "AllowPublicRegistration";
    private const string KeyMaintenanceMode = "MaintenanceMode";
    private const string KeyWarningBanThreshold = "WarningBanThreshold";

    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IAuditLogWriter _audit;
    private readonly AppOptions _appOptions;

    public PlatformSettingsService(
        IUnitOfWork uow,
        IClock clock,
        IAuditLogWriter audit,
        IOptions<AppOptions> appOptions)
    {
        _uow = uow;
        _clock = clock;
        _audit = audit;
        _appOptions = appOptions.Value;
    }

    public async Task<PlatformSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _uow.PlatformSettings.Query().AsNoTracking()
            .ToListAsync(cancellationToken);
        var map = rows.ToDictionary(r => r.Key, r => r.Value, StringComparer.OrdinalIgnoreCase);
        var updatedAt = rows.Count > 0 ? rows.Max(r => r.UpdatedAt) : _clock.UtcNow;

        return new PlatformSettingsDto(
            GetString(map, KeyAdminTheme, "dark"),
            GetString(map, KeyWeekStartsOn, _appOptions.WeekStartsOn),
            GetInt(map, KeyMaxUploadMb, _appOptions.MaxUploadMb, 1, 100),
            GetInt(map, KeyDefaultFocusMinutes, _appOptions.DefaultPomodoro.FocusMinutes, 5, 180),
            GetInt(map, KeyDefaultBreakMinutes, _appOptions.DefaultPomodoro.BreakMinutes, 1, 60),
            GetInt(map, KeyDefaultLongBreakMinutes, _appOptions.DefaultPomodoro.LongBreakMinutes, 5, 90),
            GetBool(map, KeyAllowPublicRegistration, true),
            GetBool(map, KeyMaintenanceMode, false),
            GetInt(map, KeyWarningBanThreshold, 3, 2, 10),
            updatedAt);
    }

    public async Task<PlatformSettingsDto> UpdateAsync(string adminUserId, UpdatePlatformSettingsRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await _uow.Users.GetByIdAsync(adminUserId, cancellationToken)
            ?? throw new ForbiddenException("Only an active admin may perform this action.");
        if (!admin.IsActive || admin.Role != UserRole.Admin)
        {
            throw new ForbiddenException("Only an active admin may perform this action.", "forbidden");
        }

        var theme = string.Equals(request.AdminTheme?.Trim(), "light", StringComparison.OrdinalIgnoreCase) ? "light" : "dark";
        if (!Enum.TryParse<DayOfWeek>(request.WeekStartsOn?.Trim(), true, out var weekDay))
        {
            throw new ValidationException("Week start day must be a valid day of week.", new { field = "weekStartsOn" });
        }

        if (request.MaxUploadMb is < 1 or > 100)
        {
            throw new ValidationException("Max upload size must be between 1 and 100 MB.", new { field = "maxUploadMb" });
        }

        if (request.DefaultFocusMinutes is < 5 or > 180)
        {
            throw new ValidationException("Default focus minutes must be between 5 and 180.", new { field = "defaultFocusMinutes" });
        }

        if (request.DefaultBreakMinutes is < 1 or > 60)
        {
            throw new ValidationException("Default break minutes must be between 1 and 60.", new { field = "defaultBreakMinutes" });
        }

        if (request.DefaultLongBreakMinutes is < 5 or > 90)
        {
            throw new ValidationException("Default long break minutes must be between 5 and 90.", new { field = "defaultLongBreakMinutes" });
        }

        if (request.WarningBanThreshold is < 2 or > 10)
        {
            throw new ValidationException("Warning ban threshold must be between 2 and 10.", new { field = "warningBanThreshold" });
        }

        var now = _clock.UtcNow;
        var pairs = new Dictionary<string, string>
        {
            [KeyAdminTheme] = theme,
            [KeyWeekStartsOn] = weekDay.ToString(),
            [KeyMaxUploadMb] = request.MaxUploadMb.ToString(),
            [KeyDefaultFocusMinutes] = request.DefaultFocusMinutes.ToString(),
            [KeyDefaultBreakMinutes] = request.DefaultBreakMinutes.ToString(),
            [KeyDefaultLongBreakMinutes] = request.DefaultLongBreakMinutes.ToString(),
            [KeyAllowPublicRegistration] = request.AllowPublicRegistration ? "true" : "false",
            [KeyMaintenanceMode] = request.MaintenanceMode ? "true" : "false",
            [KeyWarningBanThreshold] = request.WarningBanThreshold.ToString()
        };

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            var existing = await _uow.PlatformSettings.Query().ToListAsync(ct);
            var existingMap = existing.ToDictionary(e => e.Key, StringComparer.OrdinalIgnoreCase);

            foreach (var (key, value) in pairs)
            {
                if (existingMap.TryGetValue(key, out var row))
                {
                    row.Value = value;
                    row.UpdatedAt = now;
                    row.UpdatedByUserId = admin.UserId;
                    _uow.PlatformSettings.Update(row);
                }
                else
                {
                    await _uow.PlatformSettings.AddAsync(new PlatformSetting
                    {
                        Key = key,
                        Value = value,
                        UpdatedAt = now,
                        UpdatedByUserId = admin.UserId
                    }, ct);
                }
            }

            var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Updated platform settings." : request.Reason.Trim();
            await _audit.WriteAsync(admin.UserId, admin.Email, "settings.update", "PlatformSettings", "global",
                $"{reason} (Theme={theme}, MaxUpload={request.MaxUploadMb}MB, Reg={request.AllowPublicRegistration}, Maint={request.MaintenanceMode})", ct);

            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        return await GetAsync(cancellationToken);
    }

    private static string GetString(IReadOnlyDictionary<string, string> map, string key, string fallback)
        => map.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val) ? val : fallback;

    private static int GetInt(IReadOnlyDictionary<string, string> map, string key, int fallback, int min, int max)
        => map.TryGetValue(key, out var val) && int.TryParse(val, out var parsed)
            ? Math.Clamp(parsed, min, max)
            : fallback;

    private static bool GetBool(IReadOnlyDictionary<string, string> map, string key, bool fallback)
        => map.TryGetValue(key, out var val) && bool.TryParse(val, out var parsed)
            ? parsed
            : fallback;
}

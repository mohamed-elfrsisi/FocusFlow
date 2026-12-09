namespace FocusFlow.BLL.DTOs.Platform;

public record UpdatePlatformSettingsRequest(
    string AdminTheme,
    string WeekStartsOn,
    int MaxUploadMb,
    int DefaultFocusMinutes,
    int DefaultBreakMinutes,
    int DefaultLongBreakMinutes,
    bool AllowPublicRegistration,
    bool MaintenanceMode,
    int WarningBanThreshold,
    string? Reason);

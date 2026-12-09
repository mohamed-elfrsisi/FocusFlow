namespace FocusFlow.BLL.DTOs.Administration.Analytics;

public record AdminGlobalAnalyticsDto(
    int ActiveUsers7d,
    int NewRegistrations30d,
    int TotalSessions,
    int TotalMessages,
    IReadOnlyList<AdminChartPointDto> RegistrationsTrend,
    IReadOnlyList<AdminChartPointDto> ActivityTrend,
    IReadOnlyList<AdminFeatureUsageDto> FeatureUsage,
    IReadOnlyList<AdminChartPointDto> DeviceDistribution,
    IReadOnlyList<AdminChartPointDto> BrowserDistribution,
    IReadOnlyList<AdminCountryStatDto> Countries,
    string GeographicNote,
    IReadOnlyList<AdminChartPointDto>? PeakHours = null,
    string? PeakHourSummary = null);

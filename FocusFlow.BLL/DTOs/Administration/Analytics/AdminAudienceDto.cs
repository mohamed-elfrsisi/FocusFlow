namespace FocusFlow.BLL.DTOs.Administration.Analytics;

public record AdminAudienceDto(
    int TotalVisits,
    int UniqueVisitors,
    IReadOnlyList<AdminCountryStatDto> Countries,
    IReadOnlyList<AdminChartPointDto> DeviceDistribution,
    IReadOnlyList<AdminChartPointDto> BrowserDistribution,
    IReadOnlyList<AdminLocationVisitDto> RecentVisits,
    string Note);

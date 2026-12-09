namespace FocusFlow.BLL.DTOs.Administration.Analytics;

public record AdminLocationVisitDto(
    string Country,
    string CountryCode,
    string? City,
    string Path,
    string DeviceType,
    string Browser,
    DateTime VisitedAt,
    bool Authenticated);

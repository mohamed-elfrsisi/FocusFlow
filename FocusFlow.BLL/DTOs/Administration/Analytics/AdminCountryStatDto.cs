namespace FocusFlow.BLL.DTOs.Administration.Analytics;

public record AdminCountryStatDto(string Country, string CountryCode, int Visitors, int ActiveUsers, int NewRegistrations);

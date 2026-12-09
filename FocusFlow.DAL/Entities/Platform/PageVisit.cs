namespace FocusFlow.DAL.Entities.Platform;

public class PageVisit
{
    public long PageVisitId { get; set; }
    public string? UserId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? IpHash { get; set; }
    public string? CountryCode { get; set; }
    public string? CountryName { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? DeviceType { get; set; }
    public string? Browser { get; set; }
    public string? Referrer { get; set; }
    public DateTime VisitedAt { get; set; }

    public User? User { get; set; }
}

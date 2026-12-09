namespace FocusFlow.PL.Audience.Options;

public class AudienceOptions
{
    public bool Enabled { get; set; } = true;
    public bool TrustForwardedHeaders { get; set; }
    public string HashSalt { get; set; } = string.Empty;
    public GeoIpOptions GeoIp { get; set; } = new();
}

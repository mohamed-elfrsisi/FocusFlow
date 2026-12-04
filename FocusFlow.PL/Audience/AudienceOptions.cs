namespace FocusFlow.PL.Audience;

public class AudienceOptions
{
    public bool Enabled { get; set; } = true;
    public bool TrustForwardedHeaders { get; set; }
    public string HashSalt { get; set; } = string.Empty;
    public GeoIpOptions GeoIp { get; set; } = new();
}

public class GeoIpOptions
{
    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = "https://ipwho.is/";
    public int TimeoutSeconds { get; set; } = 4;
    public int CacheMinutes { get; set; } = 720;
}

namespace FocusFlow.PL.Audience.Options;

public class GeoIpOptions
{
    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = "https://ipwho.is/";
    public int TimeoutSeconds { get; set; } = 4;
    public int CacheMinutes { get; set; } = 720;
}

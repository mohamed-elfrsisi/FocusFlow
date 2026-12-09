using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.Helpers;

public static class UserAgentInfo
{
    public static (string DeviceType, string Browser) Parse(string? userAgent)
    {
        var ua = userAgent ?? string.Empty;
        var device = ua.Contains("bot", StringComparison.OrdinalIgnoreCase)
            || ua.Contains("crawler", StringComparison.OrdinalIgnoreCase)
            || ua.Contains("spider", StringComparison.OrdinalIgnoreCase)
                ? "Bot"
                : ua.Contains("iPad", StringComparison.OrdinalIgnoreCase)
                    || ua.Contains("Tablet", StringComparison.OrdinalIgnoreCase)
                    || (ua.Contains("Android", StringComparison.OrdinalIgnoreCase) && !ua.Contains("Mobile", StringComparison.OrdinalIgnoreCase))
                    ? "Tablet"
                    : ua.Contains("Mobi", StringComparison.OrdinalIgnoreCase)
                        || ua.Contains("Android", StringComparison.OrdinalIgnoreCase)
                        || ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase)
                        ? "Mobile"
                        : "Desktop";

        var browser = ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase)
            ? "Edge"
            : ua.Contains("OPR/", StringComparison.OrdinalIgnoreCase) || ua.Contains("Opera", StringComparison.OrdinalIgnoreCase)
                ? "Opera"
                : ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase)
                    ? "Firefox"
                    : ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase) || ua.Contains("CriOS", StringComparison.OrdinalIgnoreCase)
                        ? "Chrome"
                        : ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase)
                            ? "Safari"
                            : "Other";

        return (device, browser);
    }
}

using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience;

public record GeoIpResult(string CountryCode, string CountryName, string? Region, string? City);

public interface IGeoIpService
{
    Task<GeoIpResult?> LookupAsync(string? ipAddress, CancellationToken cancellationToken = default);
}

public sealed class IpWhoIsGeoIpService : IGeoIpService
{
    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly GeoIpOptions _options;
    private readonly ILogger<IpWhoIsGeoIpService> _logger;

    public IpWhoIsGeoIpService(
        HttpClient http,
        IMemoryCache cache,
        IOptions<AudienceOptions> options,
        ILogger<IpWhoIsGeoIpService> logger)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(Math.Clamp(options.Value.GeoIp.TimeoutSeconds, 1, 15));
        _cache = cache;
        _options = options.Value.GeoIp;
        _logger = logger;
    }

    public async Task<GeoIpResult?> LookupAsync(string? ipAddress, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(ipAddress))
        {
            return null;
        }

        if (!IPAddress.TryParse(ipAddress, out var parsed))
        {
            return null;
        }

        if (IPAddress.IsLoopback(parsed) || IsPrivate(parsed))
        {
            return new GeoIpResult("LO", "Local network", null, null);
        }

        var key = $"geoip:{parsed}";
        if (_cache.TryGetValue(key, out GeoIpResult? cached))
        {
            return cached;
        }

        try
        {
            var baseUrl = _options.BaseUrl.EndsWith('/') ? _options.BaseUrl : _options.BaseUrl + "/";
            var url = $"{baseUrl}{Uri.EscapeDataString(parsed.ToString())}?fields=success,country,country_code,region,city";
            using var response = await _http.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;

            if (root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.False)
            {
                return null;
            }

            var code = ReadString(root, "country_code");
            var country = ReadString(root, "country");
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(country))
            {
                return null;
            }

            var result = new GeoIpResult(
                code.Trim().ToUpperInvariant(),
                country.Trim(),
                ReadString(root, "region"),
                ReadString(root, "city"));

            _cache.Set(key, result, TimeSpan.FromMinutes(Math.Clamp(_options.CacheMinutes, 1, 10080)));
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "IP geolocation lookup failed for {IpAddress}.", ipAddress);
            return null;
        }
    }

    private static string? ReadString(JsonElement root, string name)
        => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool IsPrivate(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();
            return bytes[0] == 10
                || bytes[0] == 127
                || (bytes[0] == 169 && bytes[1] == 254)
                || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
                || (bytes[0] == 192 && bytes[1] == 168);
        }

        return address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal;
    }
}

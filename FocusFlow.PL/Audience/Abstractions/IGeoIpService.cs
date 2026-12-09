using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.Abstractions;

public interface IGeoIpService
{
    Task<GeoIpResult?> LookupAsync(string? ipAddress, CancellationToken cancellationToken = default);
}

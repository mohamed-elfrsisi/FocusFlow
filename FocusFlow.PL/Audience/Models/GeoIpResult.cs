using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.Models;

public record GeoIpResult(string CountryCode, string CountryName, string? Region, string? City);

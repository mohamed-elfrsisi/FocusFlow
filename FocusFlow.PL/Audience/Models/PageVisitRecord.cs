using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.Models;

public record PageVisitRecord(
    string? UserId,
    string Path,
    string? IpAddress,
    string? UserAgent,
    string? Referrer,
    DateTime VisitedAt);

using System.Security.Claims;
using System.Text;
using FocusFlow.BLL.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FocusFlow.PL.Services;

public record JwtTokenResult(string Token, DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    JwtTokenResult CreateToken(UserDto user);
}

/// <summary>Issues signed JWT access tokens (HS256). The key comes from Jwt:Key and never leaves the server.</summary>
public class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;
    private readonly IClock _clock;
    private readonly JsonWebTokenHandler _handler = new();

    public JwtTokenService(IOptions<JwtOptions> options, IClock clock)
    {
        _options = options.Value;
        _clock = clock;
    }

    public JwtTokenResult CreateToken(UserDto user)
    {
        var now = _clock.UtcNow;
        var expires = now.AddDays(Math.Max(1, _options.ExpiryDays));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtClaimNames.Name, user.FullName),
                new Claim(JwtClaimNames.Role, user.Role),
                new Claim(JwtClaimNames.EmailVerified, user.EmailVerified ? "true" : "false")
            }),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        return new JwtTokenResult(_handler.CreateToken(descriptor), expires);
    }
}

public static class JwtClaimNames
{
    public const string Name = "name";
    public const string Role = "role";
    public const string EmailVerified = "email_verified";
}

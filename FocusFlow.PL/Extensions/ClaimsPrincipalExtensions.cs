using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FocusFlow.PL.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Returns the authenticated user's id (a string). Works for both the auth cookie and JWT bearer tokens.
    /// </summary>
    public static string GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        return value;
    }

    public static string GetFullName(this ClaimsPrincipal principal)
        => principal.FindFirstValue(ClaimTypes.Name) ?? principal.FindFirstValue("name") ?? string.Empty;

    public static string GetEmail(this ClaimsPrincipal principal)
        => principal.FindFirstValue(ClaimTypes.Email) ?? principal.FindFirstValue(JwtRegisteredClaimNames.Email) ?? string.Empty;

    public static string GetRole(this ClaimsPrincipal principal)
        => principal.FindFirstValue(ClaimTypes.Role) ?? principal.FindFirstValue("role") ?? "User";

    public static bool IsEmailVerified(this ClaimsPrincipal principal)
        => bool.TryParse(principal.FindFirstValue("email_verified"), out var verified) && verified;
}

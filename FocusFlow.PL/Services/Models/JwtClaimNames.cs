using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FocusFlow.PL.Services.Models;

public static class JwtClaimNames
{
    public const string Name = "name";
    public const string Role = "role";
    public const string EmailVerified = "email_verified";
}

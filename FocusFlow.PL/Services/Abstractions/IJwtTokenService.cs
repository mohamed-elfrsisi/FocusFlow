using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FocusFlow.PL.Services.Abstractions;

public interface IJwtTokenService
{
    JwtTokenResult CreateToken(UserDto user);
}

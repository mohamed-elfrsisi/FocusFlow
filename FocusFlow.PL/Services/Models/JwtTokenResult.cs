using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FocusFlow.PL.Services.Models;

public record JwtTokenResult(string Token, DateTime ExpiresAtUtc);

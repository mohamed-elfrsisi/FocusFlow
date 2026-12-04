using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

using FocusFlow.PL.Services;

namespace FocusFlow.PL.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IOAuthService _oauth;
    private readonly IJwtTokenService _jwt;
    private readonly IAuthEventLogger _authEvents;

    public AuthController(IAuthService auth, IOAuthService oauth, IJwtTokenService jwt, IAuthEventLogger authEvents)
    {
        _auth = auth;
        _oauth = oauth;
        _jwt = jwt;
        _authEvents = authEvents;
    }

    [HttpPost("signup")]
    public async Task<IActionResult> Signup([FromBody] SignupRequest request, CancellationToken cancellationToken)
    {
        var result = await _auth.SignupAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await _auth.VerifyEmailAsync(request, cancellationToken);
        return Ok(new MessageResponse("Email verified."));
    }

    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequest request, CancellationToken cancellationToken)
        => Ok(await _auth.ResendVerificationAsync(request, cancellationToken));

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _auth.LoginAsync(request, cancellationToken);
            await HttpContext.SignInUserAsync(result.User);
            await _authEvents.LogAsync(HttpContext, FocusFlow.DAL.Entities.AuthEventType.LoginSuccess,
                result.User.UserId, result.User.Email, "password", cancellationToken);
            return Ok(new { user = result.User });
        }
        catch
        {
            await _authEvents.LogAsync(HttpContext, FocusFlow.DAL.Entities.AuthEventType.LoginFailed,
                null, request.Email, "password", cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Issues a JWT access token for API / non-browser clients. Does not set the auth cookie.
    /// Send it as <c>Authorization: Bearer &lt;token&gt;</c> (or <c>?access_token=</c> for SignalR).
    /// </summary>
    [HttpPost("token")]
    public async Task<IActionResult> Token([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _auth.LoginAsync(request, cancellationToken);
        await _authEvents.LogAsync(HttpContext, FocusFlow.DAL.Entities.AuthEventType.LoginSuccess,
            result.User.UserId, result.User.Email, "token", cancellationToken);
        var token = _jwt.CreateToken(result.User);
        return Ok(new
        {
            tokenType = "Bearer",
            accessToken = token.Token,
            expiresAt = token.ExpiresAtUtc,
            user = result.User
        });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var userId = User.GetUserId();
        var user = new UserDto(
            userId,
            User.GetFullName(),
            User.GetEmail(),
            null,
            User.IsEmailVerified(),
            User.GetRole());
        return Ok(user);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new MessageResponse("Signed out."));
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
        => Ok(await _auth.ForgotPasswordAsync(request, cancellationToken));

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
        => Ok(await _auth.ResetPasswordAsync(request, cancellationToken));

    [HttpGet("oauth/{provider}/start")]
    public IActionResult StartOAuth(string provider, [FromQuery] string? returnUrl)
    {
        try
        {
            return Redirect(_oauth.BuildAuthorizationUrl(provider, returnUrl));
        }
        catch (AppException ex)
        {
            return Redirect(_oauth.BuildErrorRedirect(ex.Message));
        }
    }

    [HttpGet("oauth/{provider}/callback")]
    public async Task<IActionResult> OAuthCallback(
        string provider,
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(error))
        {
            return Redirect(_oauth.BuildErrorRedirect(error));
        }

        try
        {
            var result = await _oauth.HandleCallbackAsync(provider, code ?? string.Empty, state, cancellationToken);
            await HttpContext.SignInUserAsync(result.Auth.User);
            await _authEvents.LogAsync(HttpContext, FocusFlow.DAL.Entities.AuthEventType.OAuthSuccess,
                result.Auth.User.UserId, result.Auth.User.Email, provider, cancellationToken);
            return Redirect(result.RedirectUrl);
        }
        catch (AppException ex)
        {
            await _authEvents.LogAsync(HttpContext, FocusFlow.DAL.Entities.AuthEventType.OAuthFailure,
                null, null, provider, cancellationToken);
            return Redirect(_oauth.BuildErrorRedirect(ex.Message));
        }
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
        => Ok(await _auth.ChangePasswordAsync(User.GetUserId(), request, cancellationToken));
}

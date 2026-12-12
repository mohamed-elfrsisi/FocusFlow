using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Auth;

[AllowAnonymous]
[EnableRateLimiting("auth")]
public class LoginModel : PageModel
{
    private const string DefaultTarget = "/dashboard";
    private readonly IAuthService _auth;
    private readonly IAuthEventLogger _authEvents;

    public LoginModel(IAuthService auth, IAuthEventLogger authEvents)
    {
        _auth = auth;
        _authEvents = authEvents;
    }

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    [BindProperty(Name = "next", SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? Notice { get; private set; }
    public string? ErrorMessage { get; private set; }
    public bool ShowResend { get; private set; }

    public IActionResult OnGet(bool expired = false, bool deleted = false)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(Target());
        }

        Notice = expired ? ServerMessages.Localize("Your session expired. Please log in again.")
            : deleted ? ServerMessages.Localize("Your account has been deleted. You can sign up again at any time.")
            : null;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var result = await _auth.LoginAsync(new LoginRequest(Input.Email.Trim(), Input.Password), cancellationToken);
            await HttpContext.SignInUserAsync(result.User);
            await _authEvents.LogAsync(HttpContext, AuthEventType.LoginSuccess,
                result.User.UserId, result.User.Email, "password", cancellationToken);
            return LocalRedirect(Target());
        }
        catch (AppException ex)
        {
            await _authEvents.LogAsync(HttpContext, AuthEventType.LoginFailed,
                null, Input.Email, "password", cancellationToken);
            ErrorMessage = ex.Code == "email_not_verified"
                ? ServerMessages.Localize("Please verify your email before logging in. Check your inbox or resend the verification link.")
                : ServerMessages.Localize(ex.Message);
            ShowResend = ex.Code == "email_not_verified";
            return Page();
        }
    }

    public async Task<IActionResult> OnPostResendAsync(CancellationToken cancellationToken)
    {
        ModelState.Remove($"{nameof(Input)}.{nameof(LoginInput.Password)}");
        ShowResend = true;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _auth.ResendVerificationAsync(new ResendVerificationRequest(Input.Email.Trim()), cancellationToken);
            Notice = ServerMessages.Localize("If that address is registered, a new verification link is on its way.");
        }
        catch (AppException ex)
        {
            ErrorMessage = ServerMessages.Localize(ex.Message);
        }

        return Page();
    }

    private string Target()
        => !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : DefaultTarget;

    public class LoginInput
    {
        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password.")]
        [StringLength(128)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}

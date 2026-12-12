using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Auth;

[AllowAnonymous]
[EnableRateLimiting("auth")]
public class VerifyEmailModel : PageModel
{
    private readonly IAuthService _auth;

    public VerifyEmailModel(IAuthService auth)
    {
        _auth = auth;
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }

    [BindProperty]
    public string? ResendEmail { get; set; }

    public bool Verified { get; private set; }
    public bool Checked { get; private set; }
    public bool ReadyToVerify => !Verified && string.IsNullOrEmpty(ErrorMessage) && !string.IsNullOrWhiteSpace(Token);
    public string? ErrorMessage { get; private set; }
    public string? ResendNotice { get; private set; }

    public void OnGet()
    {
        Checked = true;
        if (string.IsNullOrWhiteSpace(Token))
        {
            ErrorMessage = ServerMessages.Localize("Verification links can only be used once and expire after 24 hours.");
        }
    }

    public async Task<IActionResult> OnPostVerifyAsync(CancellationToken cancellationToken)
    {
        Checked = true;
        if (string.IsNullOrWhiteSpace(Token))
        {
            ErrorMessage = ServerMessages.Localize("Verification links can only be used once and expire after 24 hours.");
            return Page();
        }

        try
        {
            await _auth.VerifyEmailAsync(new VerifyEmailRequest(Token), cancellationToken);
            Verified = true;
        }
        catch (AppException ex)
        {
            ErrorMessage = ServerMessages.Localize(ex.Message);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostResendAsync(CancellationToken cancellationToken)
    {
        Checked = true;
        ErrorMessage = ServerMessages.Localize("Verification links can only be used once and expire after 24 hours.");

        if (string.IsNullOrWhiteSpace(ResendEmail) || !ResendEmail.Contains('@'))
        {
            ModelState.AddModelError(nameof(ResendEmail), ServerMessages.Localize("Enter a valid email address."));
            return Page();
        }

        try
        {
            await _auth.ResendVerificationAsync(new ResendVerificationRequest(ResendEmail.Trim()), cancellationToken);
            ResendNotice = ServerMessages.Localize("If the account exists and is not verified, a new link is on its way.");
            ErrorMessage = null;
        }
        catch (AppException ex)
        {
            ErrorMessage = ServerMessages.Localize(ex.Message);
        }

        return Page();
    }
}

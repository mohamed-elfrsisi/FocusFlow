using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Auth;

[AllowAnonymous]
[EnableRateLimiting("auth")]
public class ForgotPasswordModel : PageModel
{
    private readonly IAuthService _auth;

    public ForgotPasswordModel(IAuthService auth)
    {
        _auth = auth;
    }

    [BindProperty]
    public ForgotInput Input { get; set; } = new();

    public bool Sent { get; private set; }
    public string? ErrorMessage { get; private set; }

    public IActionResult OnGet()
    {
        return User.Identity?.IsAuthenticated == true ? LocalRedirect("/dashboard") : Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _auth.ForgotPasswordAsync(new ForgotPasswordRequest(Input.Email.Trim()), cancellationToken);
            Sent = true;
            return Page();
        }
        catch (AppException ex)
        {
            ErrorMessage = ServerMessages.Localize(ex.Message);
            return Page();
        }
    }

    public class ForgotInput
    {
        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }
}

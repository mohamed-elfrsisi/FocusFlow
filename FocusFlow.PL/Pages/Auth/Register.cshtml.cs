using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Auth;

[AllowAnonymous]
[EnableRateLimiting("auth")]
public class RegisterModel : PageModel
{
    private readonly IAuthService _auth;

    public RegisterModel(IAuthService auth)
    {
        _auth = auth;
    }

    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }
    public string? Notice { get; private set; }
    public bool Registered { get; private set; }
    public string RegisteredEmail { get; private set; } = string.Empty;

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
            await _auth.SignupAsync(
                new SignupRequest(Input.FullName.Trim(), Input.Email.Trim(), Input.Password),
                cancellationToken);
            Registered = true;
            RegisteredEmail = Input.Email.Trim();
            return Page();
        }
        catch (ConflictException ex) when (ex.Code == "email_taken")
        {
            ModelState.AddModelError($"{nameof(Input)}.{nameof(RegisterInput.Email)}", ServerMessages.Localize("An account with this email already exists."));
            return Page();
        }
        catch (AppException ex)
        {
            ErrorMessage = ServerMessages.Localize(ex.Message);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostResendAsync(string? email, CancellationToken cancellationToken)
    {
        Registered = true;
        RegisteredEmail = email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(RegisteredEmail))
        {
            return RedirectToPage();
        }

        try
        {
            await _auth.ResendVerificationAsync(new ResendVerificationRequest(RegisteredEmail), cancellationToken);
            Notice = ServerMessages.Localize("Verification email sent.");
        }
        catch (AppException ex)
        {
            ErrorMessage = ServerMessages.Localize(ex.Message);
        }

        return Page();
    }

    public class RegisterInput
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a password.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [RegularExpression(@"^(?=.*\p{L})(?=.*\d).+$", ErrorMessage = "Include at least one letter and one number.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Repeat your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Auth;

[AllowAnonymous]
[EnableRateLimiting("auth")]
public class ResetPasswordModel : PageModel
{
    private readonly IAuthService _auth;

    public ResetPasswordModel(IAuthService auth)
    {
        _auth = auth;
    }

    [BindProperty(SupportsGet = true)]
    public string? Token { get; set; }

    [BindProperty]
    public ResetInput Input { get; set; } = new();

    public bool InvalidLink { get; private set; }
    public bool Completed { get; private set; }
    public string? ErrorMessage { get; private set; }

    public IActionResult OnGet()
    {
        if (string.IsNullOrWhiteSpace(Token))
        {
            InvalidLink = true;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Token))
        {
            InvalidLink = true;
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _auth.ResetPasswordAsync(new ResetPasswordRequest(Token, Input.NewPassword), cancellationToken);
            Completed = true;
            return Page();
        }
        catch (AppException ex)
        {
            ErrorMessage = ServerMessages.Localize(ex.Message);
            return Page();
        }
    }

    public class ResetInput
    {
        [Required(ErrorMessage = "Choose a new password.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [RegularExpression(@"^(?=.*\p{L})(?=.*\d).+$", ErrorMessage = "Include at least one letter and one number.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Repeat your new password.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Auth;

[AllowAnonymous]
public class OAuthCallbackModel : PageModel
{
    public IActionResult OnGet()
    {
        return Page();
    }
}

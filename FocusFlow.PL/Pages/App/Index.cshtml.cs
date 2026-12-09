using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.App;

[AllowAnonymous]
public class IndexModel : PageModel
{
    public IActionResult OnGet()
        => User.Identity?.IsAuthenticated == true
            ? LocalRedirect("/dashboard")
            : LocalRedirect("/login");
}

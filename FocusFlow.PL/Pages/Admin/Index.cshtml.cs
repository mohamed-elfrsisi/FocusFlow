using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Admin;

public class IndexModel : PageModel
{
    private readonly IAdminDashboardService _dashboard;

    public IndexModel(IAdminDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    public AdminOverviewDto Overview { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            var next = Uri.EscapeDataString(Request.Path + Request.QueryString);
            return Redirect("/login?next=" + next);
        }

        if (!User.IsInRole("Admin"))
        {
            return Redirect("/dashboard");
        }

        Overview = await _dashboard.GetOverviewAsync(cancellationToken);
        return Page();
    }
}

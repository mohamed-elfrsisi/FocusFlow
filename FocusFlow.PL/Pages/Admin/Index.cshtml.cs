using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Admin;

[Authorize]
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
        if (!User.IsInRole("Admin"))
        {
            return Redirect("/dashboard.html");
        }

        Overview = await _dashboard.GetOverviewAsync(cancellationToken);
        return Page();
    }
}

using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Admin;

public class AudienceModel : PageModel
{
    private readonly IAdminAnalyticsService _analytics;

    public AudienceModel(IAdminAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [BindProperty(SupportsGet = true)]
    public DateTime? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? To { get; set; }

    public AdminAudienceDto Audience { get; private set; } = null!;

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

        Audience = await _analytics.GetAudienceAsync(From, To, cancellationToken);
        return Page();
    }
}

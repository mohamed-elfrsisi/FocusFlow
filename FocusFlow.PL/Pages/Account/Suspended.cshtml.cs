using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FocusFlow.PL.Pages.Account;

/// <summary>
/// Shown to a signed-in user whose account is switched off (suspension or ban). UserAccessMiddleware
/// redirects page requests here while the account is inactive, so this page must stay reachable then.
/// </summary>
public class SuspendedModel : PageModel
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly AppOptions _app;

    public SuspendedModel(IUnitOfWork uow, IClock clock, IOptions<AppOptions> app)
    {
        _uow = uow;
        _clock = clock;
        _app = app.Value;
    }

    public bool IsBanned { get; private set; }
    public string? Reason { get; private set; }
    public string? EndsOn { get; private set; }
    public string? SupportEmail { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Redirect("/login");
        }

        var userId = User.GetUserId();
        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return LocalRedirect("/login");
        }

        if (user.IsActive)
        {
            return LocalRedirect("/dashboard");
        }

        var restrictions = await _uow.UserRestrictions.FindAsync(
            r => r.UserId == userId && r.IsActive, cancellationToken);
        var restriction = restrictions
            .Where(r => r.Type is RestrictionType.Suspension or RestrictionType.Ban)
            .OrderByDescending(r => r.IssuedAt)
            .FirstOrDefault();

        IsBanned = restriction?.Type == RestrictionType.Ban;
        Reason = string.IsNullOrWhiteSpace(restriction?.Reason) ? null : restriction!.Reason.Trim();
        SupportEmail = string.IsNullOrWhiteSpace(_app.SupportEmail) ? null : _app.SupportEmail.Trim();

        var expires = restriction?.ExpiresAt;
        if (expires is not null && expires.Value > _clock.UtcNow)
        {
            EndsOn = expires.Value.ToLocalTime().ToString("d MMMM yyyy", CultureInfo.CurrentCulture);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return LocalRedirect("/login");
    }
}

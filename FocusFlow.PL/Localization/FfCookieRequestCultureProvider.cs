using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;

namespace FocusFlow.PL.Localization;

public sealed class FfCookieRequestCultureProvider : IRequestCultureProvider
{
    public const string CookieName = "ff_lang";

    public Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var value = httpContext.Request.Cookies[CookieName];
        if (string.Equals(value, "ar", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult("ar"));
        }

        if (string.Equals(value, "en", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult("en"));
        }

        return Task.FromResult<ProviderCultureResult?>(null);
    }
}

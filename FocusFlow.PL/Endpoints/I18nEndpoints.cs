using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.Json;
using FocusFlow.PL.Resources;
using Microsoft.Extensions.Caching.Memory;

namespace FocusFlow.PL.Endpoints;

/// <summary>
/// Serves the key -> text map for one culture so the browser can translate
/// client-rendered markup with exactly the keys the Razor pages use.
/// One endpoint, two representations: JSON by default, and
/// <c>?js=1</c> which returns <c>window.__I18N__ = {...}</c> for a plain
/// script tag (so <c>I18n.t("Key")</c> is available synchronously to every
/// script that runs after it).
/// </summary>
public static class I18nEndpoints
{
    private const string ResourceBaseName = "FocusFlow.PL.Resources.SharedResource";
    private const string CacheKeyPrefix = "i18n:";

    private static readonly ResourceManager Resources =
        new(ResourceBaseName, typeof(SharedResource).Assembly);

    public static void MapI18nEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/i18n/{culture}", (string culture, HttpContext http, IMemoryCache cache) =>
        {
            var normalized = NormalizeCulture(culture);
            // Keyed by build as well as culture: a resx change under hot reload keeps the same
            // process, and without the build stamp the old map would survive for 30 minutes.
            var strings = cache.GetOrCreate(CacheKeyPrefix + normalized + ":" + I18nVersion.Value, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
                return LoadStrings(normalized);
            }) ?? new Dictionary<string, string>(StringComparer.Ordinal);

            // Revalidated on every page load: a stale copy makes client-rendered text show
            // raw keys until the browser cache expires, which is what happened after the last deploy.
            http.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            http.Response.Headers.Pragma = "no-cache";

            if (http.Request.Query.ContainsKey("js"))
            {
                var payload = JsonSerializer.Serialize(new { culture = normalized, strings });
                return Results.Content("window.__I18N__=" + payload + ";", "application/javascript; charset=utf-8");
            }

            return Results.Json(new { culture = normalized, strings });
        }).AllowAnonymous();
    }

    /// <summary>Only the cultures the app ships are accepted; anything else falls back to English.</summary>
    private static string NormalizeCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return "en";
        }

        var trimmed = culture.Trim();
        if (trimmed.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
        {
            return "ar";
        }

        return "en";
    }

    private static Dictionary<string, string> LoadStrings(string culture)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        ResourceSet? set;
        try
        {
            set = Resources.GetResourceSet(new CultureInfo(culture), createIfNotExists: true, tryParents: true);
        }
        catch (MissingManifestResourceException)
        {
            return map;
        }

        if (set is null)
        {
            return map;
        }

        foreach (DictionaryEntry entry in set)
        {
            if (entry.Key is string key && entry.Value is string value && !string.IsNullOrEmpty(value))
            {
                map[key] = value;
            }
        }

        return map;
    }
}

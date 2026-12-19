using System.Reflection;

namespace FocusFlow.PL.Localization;

/// <summary>
/// Build stamp for the i18n script URL.
/// <para>
/// The key -&gt; text map is fetched once per page load from /api/i18n/{culture}?js=1.
/// That URL never changed, so a browser could keep serving the previous build's map after
/// a deploy and client-rendered text fell back to raw keys until the cache expired. The
/// module version changes on every build, so the URL changes with it.
/// </para>
/// </summary>
public static class I18nVersion
{
    public static string Value { get; } =
        (Assembly.GetEntryAssembly() ?? typeof(I18nVersion).Assembly)
        .ManifestModule.ModuleVersionId.ToString("N");
}

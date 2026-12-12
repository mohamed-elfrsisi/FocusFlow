using System.Globalization;

namespace FocusFlow.BLL.Localization;

public static class CultureText
{
    public static bool IsArabic =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("ar", StringComparison.OrdinalIgnoreCase);

    public static string T(string english, string arabic) => IsArabic ? arabic : english;
}

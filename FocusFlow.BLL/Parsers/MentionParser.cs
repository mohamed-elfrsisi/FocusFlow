using System.Text.RegularExpressions;

namespace FocusFlow.BLL.Parsers;

public static class MentionParser
{
    private static readonly Regex Pattern = new(@"(?<![\w@])@([A-Za-z0-9_.]{3,32})", RegexOptions.Compiled);

    public static IReadOnlyCollection<string> ExtractNicknames(string content)
        => Pattern.Matches(content)
            .Select(m => m.Groups[1].Value.TrimEnd('.'))
            .Where(n => n.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToList();
}

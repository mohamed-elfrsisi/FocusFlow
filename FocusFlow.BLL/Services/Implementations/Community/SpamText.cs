using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace FocusFlow.BLL.Services.Implementations.Community;

/// <summary>Text heuristics shared by the spam guard and the AI message report.</summary>
internal static class SpamText
{
    private static readonly Regex LatinToken = new("[A-Za-z]+", RegexOptions.Compiled);
    private static readonly Regex RepeatedLetters = new(@"(\w)\1{2,}", RegexOptions.Compiled);
    private static readonly ConcurrentDictionary<string, Regex> ProfanityPatterns = new();
    private const string Vowels = "aeiouy";
    private static readonly string[] LaughUnits = { "ha", "ah", "he", "eh", "hi", "ih", "ho", "oh", "hu", "uh" };

    // Pairs that appear in ordinary English words. A token built mostly from pairs outside this set is not a word.
    private static readonly HashSet<string> CommonBigrams = new(StringComparer.Ordinal)
    {
        "th", "he", "in", "er", "an", "re", "on", "at", "en", "nd", "ti", "es", "or", "te", "of", "ed", "is", "it",
        "al", "ar", "st", "to", "nt", "ng", "se", "ha", "as", "ou", "io", "le", "ve", "co", "me", "de", "hi", "ri",
        "ro", "ic", "ne", "ea", "ra", "ce", "li", "ch", "ll", "be", "ma", "si", "om", "ur", "ca", "el", "ta", "la",
        "ns", "di", "fo", "ho", "pe", "ec", "pr", "no", "ct", "us", "ac", "ot", "il", "tr", "ly", "nc", "et", "ut",
        "ss", "so", "rs", "un", "lo", "wa", "ge", "ie", "wh", "ee", "wi", "em", "ad", "ol", "rt", "po", "we", "na",
        "ul", "ni", "ts", "mo", "ow", "pa", "im", "mi", "ai", "sh", "ir", "su", "id", "os", "iv", "ia", "am", "fi",
        "ci", "vi", "pl", "ig", "tu", "ev", "ld", "ry", "mp", "fe", "bl", "ab", "gh", "ty", "op", "wo", "sa", "ay",
        "ex", "ke", "fr", "oo", "av", "ag", "if", "ap", "gr", "od", "bo", "sp", "rd", "do", "uc", "bu", "ei", "ov",
        "by", "rm", "ep", "tt", "oc", "fa", "ef", "cu", "rn", "sc", "gi", "da", "yo", "cr", "cl", "du", "ga", "qu",
        "ue", "ff", "ba", "ey", "ls", "va", "um", "pp", "ua", "up", "lu", "go", "ht", "ru", "ug", "ds", "lt", "pi",
        "rc", "rr", "eg", "au", "ck", "ew", "mu", "br", "bi", "pt", "ak", "pu", "ui", "rg", "ib", "tl", "ny", "ki",
        "rk", "ys", "ob", "mm", "fu", "ph", "og", "ms", "ye", "ud", "mb", "ip", "ub", "oi", "rl", "gu", "dr", "cc",
        "tw", "ft", "wn", "nu", "af", "hu", "nn", "eo", "vo", "rv", "nf", "xp", "gn", "sm", "fl", "iz", "ok", "ks",
        "dh", "ja", "je", "jo", "ju", "ka", "ko", "ku", "za", "ze", "zi", "zo", "az", "ez", "oz", "uz", "yb", "yd",
        "yg", "yl", "ym", "yn", "yp", "yr", "yt", "yw", "wr", "sw", "sn", "sl", "sk", "sq", "kn", "ps"
    };

    /// <summary>True when the content contains a configured word as a whole token, ignoring case and letter runs.</summary>
    public static bool ContainsProfanity(string? content, IReadOnlyList<string>? words)
    {
        if (string.IsNullOrWhiteSpace(content) || words is null || words.Count == 0)
        {
            return false;
        }

        var key = string.Join("|", words
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .Select(word => word.Trim().ToLowerInvariant())
            .Distinct());
        if (key.Length == 0)
        {
            return false;
        }

        return ProfanityPatterns.GetOrAdd(key, BuildProfanityPattern).IsMatch(RepeatedLetters.Replace(content, "$1"));
    }

    /// <summary>True when the message is made of wordless tokens rather than words.</summary>
    public static bool LooksLikeGibberish(string? content, SpamOptions options)
    {
        var tokens = 0;
        var gibberish = 0;
        foreach (Match match in LatinToken.Matches(content ?? string.Empty))
        {
            tokens++;
            if (IsGibberish(match.Value, options))
            {
                gibberish++;
            }
        }

        return gibberish >= Math.Max(1, options.GibberishMinTokens) || (gibberish == 1 && tokens == 1);
    }

    private static Regex BuildProfanityPattern(string key)
        => new(@"\b(?:" + string.Join("|", key.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape)) + @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static bool IsGibberish(string token, SpamOptions options)
    {
        if (token.Length < options.GibberishMinLength)
        {
            return false;
        }

        if (IsLaughter(token))
        {
            return false;
        }

        if (IsRepeatedUnit(token))
        {
            return true;
        }

        var vowels = token.Count(letter => Vowels.Contains(char.ToLowerInvariant(letter)));
        if (vowels == 0)
        {
            return true;
        }

        return CommonBigramRatio(token) < options.GibberishBigramRatio;
    }

    private static bool IsLaughter(string token)
        => token.Length >= 4 && token.Length % 2 == 0
            && LaughUnits.Contains(token.Substring(0, 2).ToLowerInvariant())
            && IsRepeatedUnit(token);

    private static bool IsRepeatedUnit(string token)
    {
        for (var unit = 1; unit <= 4 && unit * 3 <= token.Length; unit++)
        {
            if (token.Length % unit != 0)
            {
                continue;
            }

            var repeated = true;
            for (var i = unit; i < token.Length && repeated; i++)
            {
                repeated = token[i] == token[i % unit];
            }

            if (repeated)
            {
                return true;
            }
        }

        return false;
    }

    private static double CommonBigramRatio(string token)
    {
        var lower = token.ToLowerInvariant();
        var pairs = lower.Length - 1;
        if (pairs <= 0)
        {
            return 1;
        }

        var hits = 0;
        for (var i = 0; i < pairs; i++)
        {
            if (CommonBigrams.Contains(lower.Substring(i, 2)))
            {
                hits++;
            }
        }

        return (double)hits / pairs;
    }
}

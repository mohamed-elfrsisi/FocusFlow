namespace FocusFlow.BLL.Validators;

public static class EmojiValidator
{
    /// <summary>Accepts short symbol-only strings (emoji, ZWJ sequences, skin tones). Rejects letters, digits and whitespace.</summary>
    public static string Validate(string? value)
    {
        var emoji = value?.Trim() ?? string.Empty;
        if (emoji.Length is 0 or > 16 || emoji.Any(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            throw new ValidationException("Choose a valid emoji.", new { field = "emoji" });
        }

        return emoji;
    }
}

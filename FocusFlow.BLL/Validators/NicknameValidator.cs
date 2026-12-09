using System.Text.RegularExpressions;

namespace FocusFlow.BLL.Validators;

public static class NicknameValidator
{
    private static readonly Regex Pattern = new(@"^[A-Za-z0-9_.]{3,32}$", RegexOptions.Compiled);

    public static string Validate(string? value)
    {
        var nickname = (value ?? string.Empty).Trim().TrimStart('@');
        if (!Pattern.IsMatch(nickname))
        {
            throw new ValidationException("Nicknames are 3-32 characters: letters, numbers, dots and underscores.", new { field = "nickname" });
        }

        return nickname;
    }
}

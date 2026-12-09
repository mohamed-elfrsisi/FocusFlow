using System.Net.Mail;

namespace FocusFlow.BLL.Validators;

public static class InputValidator
{
    public static string RequiredText(string? value, string field, int minLength, int maxLength)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length < minLength || text.Length > maxLength)
        {
            throw new ValidationException($"{field} must be between {minLength} and {maxLength} characters.", new { field });
        }

        return text;
    }

    public static string Email(string? value)
    {
        var email = value?.Trim() ?? string.Empty;
        if (email.Length is 0 or > 256 || !MailAddress.TryCreate(email, out _))
        {
            throw new ValidationException("Enter a valid email address.", new { field = "email" });
        }

        return email;
    }

    public static void Password(string? value)
    {
        var password = value ?? string.Empty;
        if (password.Length < 8 || password.Length > 128 ||
            !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new ValidationException("Password must be at least 8 characters and contain a letter and a number.", new { field = "password" });
        }
    }

    public static TaskPriority Priority(string? value)
    {
        if (!Enum.TryParse<TaskPriority>(value, true, out var priority) || !Enum.IsDefined(priority))
        {
            throw new ValidationException("Priority must be High, Medium or Low.", new { field = "priority" });
        }

        return priority;
    }

    public static TimerMode TimerMode(string? value)
    {
        if (!Enum.TryParse<TimerMode>(value, true, out var mode) || !Enum.IsDefined(mode))
        {
            throw new ValidationException("Timer mode must be Pomodoro or Normal.", new { field = "timerMode" });
        }

        return mode;
    }

    public static StudyMode StudyMode(string? value)
    {
        if (!Enum.TryParse<StudyMode>(value, true, out var mode) || !Enum.IsDefined(mode))
        {
            throw new ValidationException("Study mode must be Pomodoro or Normal.", new { field = "studyMode" });
        }

        return mode;
    }

    public static AccessMode AccessMode(string? value)
    {
        if (!Enum.TryParse<AccessMode>(value, true, out var mode) || !Enum.IsDefined(mode))
        {
            throw new ValidationException("Access mode must be Open or Closed.", new { field = "accessMode" });
        }

        return mode;
    }

    public static GoalType GoalType(string? value)
    {
        if (!Enum.TryParse<GoalType>(value, true, out var type) || !Enum.IsDefined(type))
        {
            throw new ValidationException("Goal type must be Daily or Weekly.", new { field = "goalType" });
        }

        return type;
    }

    public static int Minutes(int? value, int fallback, string field)
    {
        var minutes = value ?? fallback;
        if (minutes is < 1 or > 180)
        {
            throw new ValidationException($"{field} must be between 1 and 180 minutes.", new { field });
        }

        return minutes;
    }

    public static int PositiveTarget(int value, string field = "targetTasks")
    {
        if (value is < 1 or > 1000)
        {
            throw new ValidationException("Target must be between 1 and 1000 tasks.", new { field });
        }

        return value;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

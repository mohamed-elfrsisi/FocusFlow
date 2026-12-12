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

    public static (string Content, string? Url, string? Name, string? Kind) Message(
        string? content,
        string? attachmentUrl,
        string? attachmentName,
        string? attachmentKind,
        int maxLength)
    {
        var text = content?.Trim() ?? string.Empty;
        var url = attachmentUrl?.Trim();
        var name = attachmentName?.Trim();
        var kind = attachmentKind?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(url))
        {
            url = null;
            name = null;
            kind = null;
        }
        else
        {
            if (!url.StartsWith("/api/chat/attachments/", StringComparison.Ordinal) || url.Length > 400)
            {
                throw new ValidationException("Invalid attachment.", new { field = "attachment" });
            }

            if (string.IsNullOrWhiteSpace(name) || name.Length > 255)
            {
                throw new ValidationException("Attachment name is required and must be 255 characters or fewer.", new { field = "attachment" });
            }

            if (kind is not ("image" or "audio" or "file"))
            {
                throw new ValidationException("Attachment type must be image, audio or file.", new { field = "attachment" });
            }
        }

        if (text.Length > maxLength || (text.Length == 0 && url is null))
        {
            throw new ValidationException($"Messages must be between 1 and {maxLength} characters.", new { field = "content" });
        }

        return (text, url, name, kind);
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

    public static string? Quadrant(string? value)
    {
        var quadrant = value?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(quadrant))
        {
            return null;
        }

        if (quadrant is not ("do" or "schedule" or "delegate" or "eliminate"))
        {
            throw new ValidationException("Quadrant must be do, schedule, delegate or eliminate.", new { field = "quadrant" });
        }

        return quadrant;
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

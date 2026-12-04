namespace FocusFlow.BLL.Options;

public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "FocusFlow";
    public string Audience { get; set; } = "FocusFlow";
    public int ExpiryDays { get; set; } = 7;
}

public class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string From { get; set; } = "no-reply@focusflow.local";
    public bool UseStartTls { get; set; } = true;
}

public class PomodoroOptions
{
    public int FocusMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
}

public class AppOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5080";
    public string WeekStartsOn { get; set; } = "Saturday";
    public int MaxUploadMb { get; set; } = 20;
    public PomodoroOptions DefaultPomodoro { get; set; } = new();
}

public class FileStorageOptions
{
    public string RootPath { get; set; } = string.Empty;
}

public class OAuthOptions
{
    public string AfterLoginUrl { get; set; } = "http://localhost:5080/oauth-callback.html";
    public OAuthProviderOptions Google { get; set; } = new();
    public OAuthProviderOptions LinkedIn { get; set; } = new();
}

public class AdminOptions
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string TimeZone { get; set; } = "Africa/Cairo";
}

public class OAuthProviderOptions
{
    public bool Enabled { get; set; } = true;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;
}

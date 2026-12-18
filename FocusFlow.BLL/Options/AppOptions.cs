namespace FocusFlow.BLL.Options;

public class AppOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5080";
    public string WeekStartsOn { get; set; } = "Saturday";
    public int MaxUploadMb { get; set; } = 20;
    /// <summary>Address shown to a suspended account. Left empty, the page asks the user to contact the administrator.</summary>
    public string SupportEmail { get; set; } = string.Empty;
    public PomodoroOptions DefaultPomodoro { get; set; } = new();
}

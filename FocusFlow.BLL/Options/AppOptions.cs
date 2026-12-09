namespace FocusFlow.BLL.Options;

public class AppOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5080";
    public string WeekStartsOn { get; set; } = "Saturday";
    public int MaxUploadMb { get; set; } = 20;
    public PomodoroOptions DefaultPomodoro { get; set; } = new();
}

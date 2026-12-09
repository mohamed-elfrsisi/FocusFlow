namespace FocusFlow.BLL.Options;

public class AiOptions
{
    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/openai/";
    public string Model { get; set; } = "gemini-4-hydrogen";
    public string[] FallbackModels { get; set; } = ["gemini-3.8-flash", "gemini-3.5-flash-lite"];
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 20;
    public int DailyQuotaPerUser { get; set; } = 20;
    public int DailyQuotaPerModel { get; set; } = 100;
    public int MaxOutputTokens { get; set; } = 900;
}

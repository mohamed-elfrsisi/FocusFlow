namespace FocusFlow.BLL.Options;

public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "FocusFlow";
    public string Audience { get; set; } = "FocusFlow";
    public int ExpiryDays { get; set; } = 7;
}

namespace FocusFlow.BLL.Options;

public class IceServerOptions
{
    public List<string> Urls { get; set; } = new();
    public string? Username { get; set; }
    public string? Credential { get; set; }
}

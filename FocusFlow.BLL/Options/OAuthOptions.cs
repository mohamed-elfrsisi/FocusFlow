namespace FocusFlow.BLL.Options;

public class OAuthOptions
{
    public string AfterLoginUrl { get; set; } = "http://localhost:5080/oauth-callback";
    public OAuthProviderOptions Google { get; set; } = new();
    public OAuthProviderOptions LinkedIn { get; set; } = new();
}

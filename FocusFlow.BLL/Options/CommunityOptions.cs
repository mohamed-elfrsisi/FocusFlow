namespace FocusFlow.BLL.Options;

public class CommunityOptions
{
    public int MaxVoiceParticipants { get; set; } = 8;
    public int MaxMessageLength { get; set; } = 2000;
    public List<IceServerOptions> IceServers { get; set; } = new()
    {
        new IceServerOptions { Urls = new List<string> { "stun:stun.l.google.com:19302" } }
    };
    public SpamOptions Spam { get; set; } = new();
}

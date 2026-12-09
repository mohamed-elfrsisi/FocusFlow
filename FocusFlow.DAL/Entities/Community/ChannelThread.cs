namespace FocusFlow.DAL.Entities.Community;

/// <summary>A nested conversation started from a message inside a channel.</summary>
public class ChannelThread
{
    public int ThreadId { get; set; }
    public int ChannelId { get; set; }
    public int RootMessageId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastActivityAt { get; set; }
    public bool IsArchived { get; set; }

    public TeamChannel Channel { get; set; } = null!;
    public User CreatedBy { get; set; } = null!;
    public ICollection<ChannelMessage> Messages { get; set; } = new List<ChannelMessage>();
}

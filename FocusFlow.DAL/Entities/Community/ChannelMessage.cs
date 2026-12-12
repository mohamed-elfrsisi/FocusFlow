namespace FocusFlow.DAL.Entities.Community;

public class ChannelMessage
{
    public int MessageId { get; set; }
    public int ChannelId { get; set; }
    public int? ThreadId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public string? AttachmentName { get; set; }
    public string? AttachmentKind { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }
    public bool IsDeleted { get; set; }

    public TeamChannel Channel { get; set; } = null!;
    public ChannelThread? Thread { get; set; }
    public User Sender { get; set; } = null!;
    public ICollection<MessageReaction> Reactions { get; set; } = new List<MessageReaction>();
}

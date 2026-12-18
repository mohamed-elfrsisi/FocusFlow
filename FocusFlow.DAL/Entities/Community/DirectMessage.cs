namespace FocusFlow.DAL.Entities.Community;

public class DirectMessage
{
    public int DirectMessageId { get; set; }
    public int ConversationId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public string? AttachmentName { get; set; }
    public string? AttachmentKind { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime? EditedAt { get; set; }
    public bool IsDeleted { get; set; }

    public DirectConversation Conversation { get; set; } = null!;
    public User Sender { get; set; } = null!;
    public ICollection<DirectMessageReaction> Reactions { get; set; } = new List<DirectMessageReaction>();
}

namespace FocusFlow.DAL.Entities.Community;

public class DirectMessage
{
    public int DirectMessageId { get; set; }
    public int ConversationId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public DateTime? ReadAt { get; set; }

    public DirectConversation Conversation { get; set; } = null!;
    public User Sender { get; set; } = null!;
}

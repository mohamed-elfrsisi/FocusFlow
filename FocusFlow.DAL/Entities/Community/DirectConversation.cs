namespace FocusFlow.DAL.Entities.Community;

/// <summary>A private conversation between two users. The ids are stored in ordinal order so a pair maps to one row.</summary>
public class DirectConversation
{
    public int ConversationId { get; set; }
    public string UserLowId { get; set; } = string.Empty;
    public string UserHighId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastMessageAt { get; set; }

    public User UserLow { get; set; } = null!;
    public User UserHigh { get; set; } = null!;
    public ICollection<DirectMessage> Messages { get; set; } = new List<DirectMessage>();
}

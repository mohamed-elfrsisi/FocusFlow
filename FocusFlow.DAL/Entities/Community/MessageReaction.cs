namespace FocusFlow.DAL.Entities.Community;

public class MessageReaction
{
    public int ReactionId { get; set; }
    public int MessageId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Emoji { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public ChannelMessage Message { get; set; } = null!;
    public User User { get; set; } = null!;
}

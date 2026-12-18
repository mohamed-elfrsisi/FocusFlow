namespace FocusFlow.DAL.Entities.Community;

public class DirectMessageReaction
{
    public int ReactionId { get; set; }
    public int DirectMessageId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Emoji { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public DirectMessage Message { get; set; } = null!;
    public User User { get; set; } = null!;
}

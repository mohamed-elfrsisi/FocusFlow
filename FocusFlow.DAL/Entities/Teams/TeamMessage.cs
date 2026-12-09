namespace FocusFlow.DAL.Entities.Teams;

public class TeamMessage
{
    public int MessageId { get; set; }
    public int TeamId { get; set; }
    public string SenderId { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }

    public Team Team { get; set; } = null!;
    public User Sender { get; set; } = null!;
}

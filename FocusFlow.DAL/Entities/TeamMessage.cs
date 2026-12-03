namespace FocusFlow.DAL.Entities;

public class TeamMessage
{
    public int MessageId { get; set; }
    public int TeamId { get; set; }
    public int SenderId { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }

    public Team Team { get; set; } = null!;
    public User Sender { get; set; } = null!;
}

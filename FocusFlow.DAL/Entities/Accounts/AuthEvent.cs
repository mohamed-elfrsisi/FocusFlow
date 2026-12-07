namespace FocusFlow.DAL.Entities.Accounts;

public class AuthEvent
{
    public int AuthEventId { get; set; }
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public AuthEventType EventType { get; set; }
    public string? Provider { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

namespace FocusFlow.DAL.Entities.Community;

public class UserBlock
{
    public string UserId { get; set; } = string.Empty;
    public string BlockedUserId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public User BlockedUser { get; set; } = null!;
}

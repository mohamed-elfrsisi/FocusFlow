namespace FocusFlow.DAL.Entities.Accounts;

public class UserToken
{
    public int TokenId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public TokenType TokenType { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }

    public User User { get; set; } = null!;
}

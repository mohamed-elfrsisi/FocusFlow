namespace FocusFlow.DAL.Entities.Accounts;

public class ExternalLogin
{
    public int ExternalLoginId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string ProviderKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
}

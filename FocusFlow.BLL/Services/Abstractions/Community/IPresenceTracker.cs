namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IPresenceTracker
{
    /// <summary>Returns true when this is the user's first live connection (they just came online).</summary>
    bool UserConnected(string userId, string connectionId);
    /// <summary>Returns true when the user's last connection closed (they just went offline).</summary>
    bool UserDisconnected(string userId, string connectionId);
    bool IsOnline(string userId);
}

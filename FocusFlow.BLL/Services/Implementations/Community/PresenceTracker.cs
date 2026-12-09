namespace FocusFlow.BLL.Services.Implementations.Community;

/// <summary>Tracks which users have at least one live connection. In-memory: register as a singleton.</summary>
public class PresenceTracker : IPresenceTracker
{
    private readonly object _gate = new();
    private readonly Dictionary<string, HashSet<string>> _connections = new();

    public bool UserConnected(string userId, string connectionId)
    {
        lock (_gate)
        {
            if (!_connections.TryGetValue(userId, out var set))
            {
                _connections[userId] = new HashSet<string> { connectionId };
                return true;
            }

            set.Add(connectionId);
            return false;
        }
    }

    public bool UserDisconnected(string userId, string connectionId)
    {
        lock (_gate)
        {
            if (!_connections.TryGetValue(userId, out var set))
            {
                return false;
            }

            set.Remove(connectionId);
            if (set.Count > 0)
            {
                return false;
            }

            _connections.Remove(userId);
            return true;
        }
    }

    public bool IsOnline(string userId)
    {
        lock (_gate)
        {
            return _connections.ContainsKey(userId);
        }
    }
}

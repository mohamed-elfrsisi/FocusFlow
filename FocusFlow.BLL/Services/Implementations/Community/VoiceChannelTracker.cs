namespace FocusFlow.BLL.Services.Implementations.Community;

/// <summary>Keeps voice channel membership in memory (one entry per connection). Register as a singleton.</summary>
public class VoiceChannelTracker : IVoiceChannelTracker
{
    private readonly object _gate = new();
    private readonly Dictionary<string, VoiceSession> _sessions = new();

    public VoiceJoinResult Join(int teamId, int channelId, string userId, string userName, string connectionId, int maxParticipants)
    {
        lock (_gate)
        {
            if (_sessions.Values.Any(s => s.ChannelId == channelId && s.UserId == userId && s.ConnectionId != connectionId))
            {
                return new VoiceJoinResult(VoiceJoinStatus.AlreadyConnected, null);
            }

            var inChannel = _sessions.Values.Count(s => s.ChannelId == channelId && s.ConnectionId != connectionId);
            if (inChannel >= maxParticipants)
            {
                return new VoiceJoinResult(VoiceJoinStatus.Full, null);
            }

            _sessions.TryGetValue(connectionId, out var previous);
            _sessions[connectionId] = new VoiceSession(teamId, channelId, userId, userName, connectionId, false, false);
            return new VoiceJoinResult(VoiceJoinStatus.Joined, previous);
        }
    }

    public VoiceSession? Leave(string connectionId)
    {
        lock (_gate)
        {
            return _sessions.Remove(connectionId, out var session) ? session : null;
        }
    }

    public VoiceSession? SetState(string connectionId, bool isMuted, bool isSharingScreen)
    {
        lock (_gate)
        {
            if (!_sessions.TryGetValue(connectionId, out var session))
            {
                return null;
            }

            var updated = session with { IsMuted = isMuted, IsSharingScreen = isSharingScreen };
            _sessions[connectionId] = updated;
            return updated;
        }
    }

    public VoiceSession? Find(string connectionId)
    {
        lock (_gate)
        {
            return _sessions.TryGetValue(connectionId, out var session) ? session : null;
        }
    }

    public bool ArePeers(string connectionA, string connectionB)
    {
        lock (_gate)
        {
            return _sessions.TryGetValue(connectionA, out var a) &&
                   _sessions.TryGetValue(connectionB, out var b) &&
                   a.ChannelId == b.ChannelId;
        }
    }

    public IReadOnlyList<VoiceParticipantDto> GetParticipants(int channelId)
    {
        lock (_gate)
        {
            return _sessions.Values
                .Where(s => s.ChannelId == channelId)
                .Select(ToDto)
                .ToList();
        }
    }

    public IReadOnlyList<VoiceChannelStateDto> GetTeamState(int teamId)
    {
        lock (_gate)
        {
            return _sessions.Values
                .Where(s => s.TeamId == teamId)
                .GroupBy(s => s.ChannelId)
                .Select(g => new VoiceChannelStateDto(g.Key, g.Select(ToDto).ToList()))
                .ToList();
        }
    }

    public int? GetChannelOfUser(string userId)
    {
        lock (_gate)
        {
            return _sessions.Values.FirstOrDefault(s => s.UserId == userId)?.ChannelId;
        }
    }

    private static VoiceParticipantDto ToDto(VoiceSession s)
        => new(s.UserId, s.UserName, s.ConnectionId, s.IsMuted, s.IsSharingScreen);
}

namespace FocusFlow.PL.Hubs;

/// <summary>Real-time channel for chat events, presence, typing indicators and WebRTC voice/screen-share signaling.</summary>
[Authorize]
public class CommunityHub : Hub
{
    private const int MaxSignalLength = 20000;

    private readonly ITeamService _teams;
    private readonly ITeamAccessGuard _guard;
    private readonly IChannelService _channels;
    private readonly IPresenceTracker _presence;
    private readonly IVoiceChannelTracker _voice;
    private readonly CommunityOptions _options;
    private readonly ILogger<CommunityHub> _logger;

    public CommunityHub(
        ITeamService teams,
        ITeamAccessGuard guard,
        IChannelService channels,
        IPresenceTracker presence,
        IVoiceChannelTracker voice,
        IOptions<CommunityOptions> options,
        ILogger<CommunityHub> logger)
    {
        _teams = teams;
        _guard = guard;
        _channels = channels;
        _presence = presence;
        _voice = voice;
        _options = options.Value;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User!.GetUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, CommunityGroups.User(userId));
        var teamGroups = await JoinTeamGroupsAsync(userId);
        if (_presence.UserConnected(userId, Context.ConnectionId))
        {
            await Clients.Groups(teamGroups).SendAsync("PresenceChanged", new PresenceChangedDto(userId, true));
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(System.Exception? exception)
    {
        var userId = Context.User!.GetUserId();
        await LeaveVoiceInternalAsync();
        if (_presence.UserDisconnected(userId, Context.ConnectionId))
        {
            var teamGroups = await TeamGroupNamesAsync(userId);
            await Clients.Groups(teamGroups).SendAsync("PresenceChanged", new PresenceChangedDto(userId, false));
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task<object> JoinTeamSpace(int teamId)
    {
        try
        {
            await _guard.EnsureMemberAsync(Context.User!.GetUserId(), teamId);
            await Groups.AddToGroupAsync(Context.ConnectionId, CommunityGroups.Team(teamId));
            return new { ok = true };
        }
        catch (System.Exception ex)
        {
            return Error(ex, "join team space");
        }
    }

    public async Task<object> Typing(int teamId, int channelId, int? threadId)
    {
        try
        {
            var user = Context.User!;
            await _guard.EnsureMemberAsync(user.GetUserId(), teamId);
            var payload = new { teamId, typing = new TypingEventDto(channelId, threadId, user.GetUserId(), user.GetFullName()) };
            await Clients.OthersInGroup(CommunityGroups.Team(teamId)).SendAsync("Typing", payload);
            return new { ok = true };
        }
        catch (System.Exception ex)
        {
            return Error(ex, "typing");
        }
    }

    public async Task<object> JoinVoice(int teamId, int channelId)
    {
        try
        {
            var user = Context.User!;
            var userId = user.GetUserId();
            await _channels.EnsureVoiceChannelAccessAsync(userId, teamId, channelId);

            var result = _voice.Join(teamId, channelId, userId, user.GetFullName(), Context.ConnectionId, _options.MaxVoiceParticipants);
            if (result.Status == VoiceJoinStatus.Full)
            {
                return new { ok = false, error = "This voice channel is full.", code = "voice_full" };
            }

            if (result.Status == VoiceJoinStatus.AlreadyConnected)
            {
                return new { ok = false, error = "You are already in this voice channel from another tab or device.", code = "voice_duplicate" };
            }

            if (result.Left is not null)
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, CommunityGroups.Voice(result.Left.ChannelId));
                await BroadcastVoiceAsync(result.Left.TeamId, result.Left.ChannelId);
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, CommunityGroups.Voice(channelId));
            await BroadcastVoiceAsync(teamId, channelId);

            // The newcomer opens a peer connection to everyone who is already here.
            var others = _voice.GetParticipants(channelId).Where(p => p.ConnectionId != Context.ConnectionId).ToList();
            return new { ok = true, participants = others, selfConnectionId = Context.ConnectionId };
        }
        catch (System.Exception ex)
        {
            return Error(ex, "join voice");
        }
    }

    public async Task<object> LeaveVoice()
    {
        await LeaveVoiceInternalAsync();
        return new { ok = true };
    }

    public async Task<object> SetVoiceState(bool isMuted, bool isSharingScreen)
    {
        var session = _voice.SetState(Context.ConnectionId, isMuted, isSharingScreen);
        if (session is null)
        {
            return new { ok = false, error = "You are not in a voice channel." };
        }

        await BroadcastVoiceAsync(session.TeamId, session.ChannelId);
        return new { ok = true };
    }

    public async Task<object> SendVoiceSignal(string targetConnectionId, string kind, string data)
    {
        if (string.IsNullOrEmpty(targetConnectionId) || string.IsNullOrEmpty(kind) || (data?.Length ?? 0) > MaxSignalLength)
        {
            return new { ok = false, error = "Invalid signal." };
        }

        if (!_voice.ArePeers(Context.ConnectionId, targetConnectionId))
        {
            return new { ok = false, error = "That participant is no longer in your voice channel." };
        }

        await Clients.Client(targetConnectionId).SendAsync("VoiceSignal", new
        {
            fromConnectionId = Context.ConnectionId,
            fromUserId = Context.User!.GetUserId(),
            kind,
            data
        });
        return new { ok = true };
    }

    private async Task LeaveVoiceInternalAsync()
    {
        var session = _voice.Leave(Context.ConnectionId);
        if (session is null)
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, CommunityGroups.Voice(session.ChannelId));
        await BroadcastVoiceAsync(session.TeamId, session.ChannelId);
    }

    private Task BroadcastVoiceAsync(int teamId, int channelId)
        => Clients.Group(CommunityGroups.Team(teamId)).SendAsync("VoiceStateChanged", new
        {
            teamId,
            channelId,
            participants = _voice.GetParticipants(channelId)
        });

    private async Task<IReadOnlyList<string>> JoinTeamGroupsAsync(string userId)
    {
        var groups = await TeamGroupNamesAsync(userId);
        foreach (var group in groups)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, group);
        }

        return groups;
    }

    private async Task<IReadOnlyList<string>> TeamGroupNamesAsync(string userId)
    {
        try
        {
            var teams = await _teams.GetTeamsAsync(userId);
            return teams.Select(t => CommunityGroups.Team(t.TeamId)).ToList();
        }
        catch (System.Exception ex)
        {
            _logger.LogWarning(ex, "Could not resolve team groups for connection {ConnectionId}.", Context.ConnectionId);
            return Array.Empty<string>();
        }
    }

    private object Error(System.Exception ex, string operation)
    {
        if (ex is AppException app)
        {
            return new { ok = false, error = app.Message, code = app.Code };
        }

        _logger.LogError(ex, "Community hub operation failed: {Operation}", operation);
        return new { ok = false, error = "Something went wrong. Please try again." };
    }
}

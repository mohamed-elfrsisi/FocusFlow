namespace FocusFlow.PL.Hubs;

[Authorize]
public class TeamHub : Hub
{
    private readonly ITeamService _teams;
    private readonly ILogger<TeamHub> Logger;

    public TeamHub(ITeamService teams, ILogger<TeamHub> logger)
    {
        _teams = teams;
        Logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User!.GetUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, TeamGroups.User(userId));
        try
        {
            var teams = await _teams.GetTeamsAsync(userId);
            foreach (var team in teams)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, TeamGroups.Team(team.TeamId));
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not add connection {ConnectionId} to team groups.", Context.ConnectionId);
        }

        await base.OnConnectedAsync();
    }

    public async Task<object> JoinTeam(int teamId)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            await _teams.GetTeamRoomAsync(userId, teamId);
            await Groups.AddToGroupAsync(Context.ConnectionId, TeamGroups.Team(teamId));
            return new { ok = true };
        }
        catch (Exception ex)
        {
            return Error(ex, "join team");
        }
    }

    public async Task<object> LeaveTeamGroup(int teamId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TeamGroups.Team(teamId));
        return new { ok = true };
    }

    public async Task<object> SendMessage(int teamId, string content)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var message = await _teams.SendMessageAsync(userId, teamId, new SendMessageRequest(content));
            return new { ok = true, message };
        }
        catch (Exception ex)
        {
            return Error(ex, "send message");
        }
    }

    private object Error(Exception ex, string operation)
    {
        if (ex is AppException app)
        {
            return new { ok = false, error = app.Message, code = app.Code };
        }

        Logger.LogError(ex, "Hub operation failed: {Operation}", operation);
        return new { ok = false, error = "Something went wrong. Please try again." };
    }
}

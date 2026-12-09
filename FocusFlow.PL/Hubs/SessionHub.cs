namespace FocusFlow.PL.Hubs;

[Authorize]
public class SessionHub : Hub
{
    private readonly ISessionService _sessions;
    private readonly ILogger<SessionHub> Logger;

    public SessionHub(ISessionService sessions, ILogger<SessionHub> logger)
    {
        _sessions = sessions;
        Logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User!.GetUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, TeamGroups.User(userId));
        await base.OnConnectedAsync();
    }

    public async Task<object> EnterSession(int sessionId)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var state = await _sessions.JoinSessionAsync(userId, sessionId);
            await Groups.AddToGroupAsync(Context.ConnectionId, SessionGroups.Session(sessionId));
            await Clients.Caller.SendAsync("RoomState", state);
            return new { ok = true };
        }
        catch (Exception ex)
        {
            return Error(ex, "enter session");
        }
    }

    public async Task<object> LeaveSession(int sessionId)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            await _sessions.LeaveSessionAsync(userId, sessionId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, SessionGroups.Session(sessionId));
            return new { ok = true };
        }
        catch (Exception ex)
        {
            return Error(ex, "leave session");
        }
    }

    public async Task<object> AddTask(int sessionId, AddSessionTaskRequest request)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var task = await _sessions.AddTaskAsync(userId, sessionId, request);
            return new { ok = true, task };
        }
        catch (Exception ex)
        {
            return Error(ex, "add task");
        }
    }

    public async Task<object> CheckTask(int sessionId, int taskId, bool isChecked)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var task = await _sessions.CheckTaskAsync(userId, sessionId, taskId, new CheckSessionTaskRequest(isChecked));
            return new { ok = true, task };
        }
        catch (Exception ex)
        {
            return Error(ex, "check task");
        }
    }

    public async Task<object> RemoveTask(int sessionId, int taskId)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            await _sessions.RemoveTaskAsync(userId, sessionId, taskId);
            return new { ok = true };
        }
        catch (Exception ex)
        {
            return Error(ex, "remove task");
        }
    }

    public async Task<object> AddSharedTask(int sessionId, CreateTeamTaskRequest request)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var task = await _sessions.AddSharedTaskAsync(userId, sessionId, request);
            return new { ok = true, task };
        }
        catch (Exception ex)
        {
            return Error(ex, "add shared task");
        }
    }

    public async Task<object> UpdateSharedTask(int sessionId, int teamTaskId, UpdateTeamTaskRequest patch)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var task = await _sessions.UpdateSharedTaskAsync(userId, sessionId, teamTaskId, patch);
            return new { ok = true, task };
        }
        catch (Exception ex)
        {
            return Error(ex, "update shared task");
        }
    }

    public async Task<object> RemoveSharedTask(int sessionId, int teamTaskId)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            await _sessions.DeleteSharedTaskAsync(userId, sessionId, teamTaskId);
            return new { ok = true };
        }
        catch (Exception ex)
        {
            return Error(ex, "remove shared task");
        }
    }

    public async Task<object> TimerAction(int sessionId, string action)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var state = await _sessions.TimerActionAsync(userId, sessionId, new TimerActionRequest(action));
            return new { ok = true, timer = state };
        }
        catch (Exception ex)
        {
            return Error(ex, "timer action");
        }
    }

    public async Task<object> CloseSession(int sessionId)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var result = await _sessions.CloseSessionAsync(userId, sessionId);
            return new { ok = true, results = result.Results };
        }
        catch (Exception ex)
        {
            return Error(ex, "close session");
        }
    }

    public async Task<object> SendMessage(int sessionId, string content)
    {
        try
        {
            var userId = Context.User!.GetUserId();
            var message = await _sessions.SendMessageAsync(userId, sessionId, new SendMessageRequest(content));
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

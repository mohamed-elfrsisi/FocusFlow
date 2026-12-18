namespace FocusFlow.PL.Controllers.Community;

[ApiController]
[Authorize]
[Route("api/friends")]
public class FriendsController : ControllerBase
{
    private readonly IFriendService _friends;
    private readonly INicknameService _nicknames;

    public FriendsController(IFriendService friends, INicknameService nicknames)
    {
        _friends = friends;
        _nicknames = nicknames;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => Ok(await _friends.GetOverviewAsync(User.GetUserId(), cancellationToken));

    [HttpPost("requests")]
    public async Task<IActionResult> SendRequest([FromBody] SendFriendRequestRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _friends.SendRequestAsync(User.GetUserId(), request, cancellationToken));

    [HttpPost("{friendshipId:int}/accept")]
    public async Task<IActionResult> Accept(int friendshipId, CancellationToken cancellationToken)
    {
        await _friends.AcceptAsync(User.GetUserId(), friendshipId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{friendshipId:int}/decline")]
    public async Task<IActionResult> Decline(int friendshipId, CancellationToken cancellationToken)
    {
        await _friends.DeclineAsync(User.GetUserId(), friendshipId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{friendshipId:int}")]
    public async Task<IActionResult> Remove(int friendshipId, CancellationToken cancellationToken)
    {
        await _friends.RemoveAsync(User.GetUserId(), friendshipId, cancellationToken);
        return NoContent();
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q, CancellationToken cancellationToken)
        => Ok(await _friends.SearchAsync(User.GetUserId(), q, cancellationToken));

    [HttpGet("nickname")]
    public async Task<IActionResult> GetNickname(CancellationToken cancellationToken)
        => Ok(await _nicknames.GetOrCreateAsync(User.GetUserId(), cancellationToken));

    [HttpPut("nickname")]
    public async Task<IActionResult> SetNickname([FromBody] SetNicknameRequest request, CancellationToken cancellationToken)
        => Ok(await _nicknames.SetAsync(User.GetUserId(), request, cancellationToken));
}

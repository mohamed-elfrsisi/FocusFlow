namespace FocusFlow.PL.Controllers.Community;

[ApiController]
[Authorize]
[Route("api/dm")]
public class DirectMessagesController : ControllerBase
{
    private readonly IDirectMessageService _messages;

    public DirectMessagesController(IDirectMessageService messages)
    {
        _messages = messages;
    }

    [HttpGet]
    public async Task<IActionResult> GetConversations(CancellationToken cancellationToken)
        => Ok(await _messages.GetConversationsAsync(User.GetUserId(), cancellationToken));

    [HttpGet("{peerId}/messages")]
    public async Task<IActionResult> GetMessages(string peerId, [FromQuery] int? before, [FromQuery] int limit, CancellationToken cancellationToken)
        => Ok(await _messages.GetMessagesAsync(User.GetUserId(), peerId, before, limit <= 0 ? 50 : limit, cancellationToken));

    [HttpPost("{peerId}/messages")]
    public async Task<IActionResult> Send(string peerId, [FromBody] SendDirectMessageRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _messages.SendAsync(User.GetUserId(), peerId, request, cancellationToken));

    [HttpPatch("{peerId}/messages/{messageId:int}")]
    public async Task<IActionResult> Edit(string peerId, int messageId, [FromBody] EditDirectMessageRequest request, CancellationToken cancellationToken)
        => Ok(await _messages.EditAsync(User.GetUserId(), peerId, messageId, request, cancellationToken));

    [HttpDelete("{peerId}/messages/{messageId:int}")]
    public async Task<IActionResult> Delete(string peerId, int messageId, CancellationToken cancellationToken)
    {
        await _messages.DeleteAsync(User.GetUserId(), peerId, messageId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{peerId}/messages/{messageId:int}/reactions")]
    public async Task<IActionResult> ToggleReaction(string peerId, int messageId, [FromBody] ToggleReactionRequest request, CancellationToken cancellationToken)
        => Ok(await _messages.ToggleReactionAsync(User.GetUserId(), peerId, messageId, request, cancellationToken));

    [HttpGet("blocks")]
    public async Task<IActionResult> GetBlockedUsers(CancellationToken cancellationToken)
        => Ok(await _messages.GetBlockedUserIdsAsync(User.GetUserId(), cancellationToken));

    [HttpGet("{peerId}/block-state")]
    public async Task<IActionResult> GetBlockState(string peerId, CancellationToken cancellationToken)
        => Ok(await _messages.GetBlockStateAsync(User.GetUserId(), peerId, cancellationToken));

    [HttpPost("{peerId}/block")]
    public async Task<IActionResult> Block(string peerId, CancellationToken cancellationToken)
    {
        await _messages.BlockUserAsync(User.GetUserId(), peerId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{peerId}/block")]
    public async Task<IActionResult> Unblock(string peerId, CancellationToken cancellationToken)
    {
        await _messages.UnblockUserAsync(User.GetUserId(), peerId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{peerId}/read")]
    public async Task<IActionResult> MarkRead(string peerId, CancellationToken cancellationToken)
    {
        await _messages.MarkReadAsync(User.GetUserId(), peerId, cancellationToken);
        return NoContent();
    }
}

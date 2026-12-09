namespace FocusFlow.PL.Controllers.Community;

[ApiController]
[Authorize]
[Route("api/teams/{teamId:int}/channels/{channelId:int}")]
public class ChannelMessagesController : ControllerBase
{
    private readonly IChannelMessageService _messages;
    private readonly IThreadService _threads;
    private readonly IReactionService _reactions;

    public ChannelMessagesController(IChannelMessageService messages, IThreadService threads, IReactionService reactions)
    {
        _messages = messages;
        _threads = threads;
        _reactions = reactions;
    }

    [HttpGet("messages")]
    public async Task<IActionResult> GetMessages(int teamId, int channelId, [FromQuery] int? threadId, [FromQuery] int? before, [FromQuery] int limit, CancellationToken cancellationToken)
        => Ok(await _messages.GetMessagesAsync(User.GetUserId(), teamId, channelId, threadId, before, limit <= 0 ? 50 : limit, cancellationToken));

    [HttpPost("messages")]
    public async Task<IActionResult> Send(int teamId, int channelId, [FromQuery] int? threadId, [FromBody] SendChannelMessageRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _messages.SendAsync(User.GetUserId(), teamId, channelId, threadId, request, cancellationToken));

    [HttpPatch("messages/{messageId:int}")]
    public async Task<IActionResult> Edit(int teamId, int channelId, int messageId, [FromBody] EditChannelMessageRequest request, CancellationToken cancellationToken)
        => Ok(await _messages.EditAsync(User.GetUserId(), teamId, messageId, request, cancellationToken));

    [HttpDelete("messages/{messageId:int}")]
    public async Task<IActionResult> Delete(int teamId, int channelId, int messageId, CancellationToken cancellationToken)
    {
        await _messages.DeleteAsync(User.GetUserId(), teamId, messageId, cancellationToken);
        return NoContent();
    }

    [HttpPost("messages/{messageId:int}/reactions")]
    public async Task<IActionResult> ToggleReaction(int teamId, int channelId, int messageId, [FromBody] ToggleReactionRequest request, CancellationToken cancellationToken)
        => Ok(await _reactions.ToggleAsync(User.GetUserId(), teamId, messageId, request, cancellationToken));

    [HttpGet("threads")]
    public async Task<IActionResult> GetThreads(int teamId, int channelId, CancellationToken cancellationToken)
        => Ok(await _threads.GetThreadsAsync(User.GetUserId(), teamId, channelId, cancellationToken));

    [HttpPost("messages/{messageId:int}/thread")]
    public async Task<IActionResult> OpenThread(int teamId, int channelId, int messageId, [FromBody] OpenThreadRequest request, CancellationToken cancellationToken)
        => Ok(await _threads.OpenThreadAsync(User.GetUserId(), teamId, channelId, messageId, request, cancellationToken));

    [HttpPost("threads/{threadId:int}/archive")]
    public async Task<IActionResult> ArchiveThread(int teamId, int channelId, int threadId, CancellationToken cancellationToken)
        => Ok(await _threads.ArchiveThreadAsync(User.GetUserId(), teamId, channelId, threadId, cancellationToken));
}

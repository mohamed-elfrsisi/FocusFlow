namespace FocusFlow.PL.Controllers.Community;

[ApiController]
[Authorize]
[Route("api/teams/{teamId:int}/channels")]
public class ChannelsController : ControllerBase
{
    private readonly IChannelService _channels;

    public ChannelsController(IChannelService channels)
    {
        _channels = channels;
    }

    [HttpGet]
    public async Task<IActionResult> GetLayout(int teamId, CancellationToken cancellationToken)
        => Ok(await _channels.GetLayoutAsync(User.GetUserId(), teamId, cancellationToken));

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(int teamId, [FromBody] CreateCategoryRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _channels.CreateCategoryAsync(User.GetUserId(), teamId, request, cancellationToken));

    [HttpPut("categories/{categoryId:int}")]
    public async Task<IActionResult> RenameCategory(int teamId, int categoryId, [FromBody] RenameCategoryRequest request, CancellationToken cancellationToken)
        => Ok(await _channels.RenameCategoryAsync(User.GetUserId(), teamId, categoryId, request, cancellationToken));

    [HttpDelete("categories/{categoryId:int}")]
    public async Task<IActionResult> DeleteCategory(int teamId, int categoryId, CancellationToken cancellationToken)
    {
        await _channels.DeleteCategoryAsync(User.GetUserId(), teamId, categoryId, cancellationToken);
        return NoContent();
    }

    [HttpPost]
    public async Task<IActionResult> CreateChannel(int teamId, [FromBody] CreateChannelRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await _channels.CreateChannelAsync(User.GetUserId(), teamId, request, cancellationToken));

    [HttpPatch("{channelId:int}")]
    public async Task<IActionResult> UpdateChannel(int teamId, int channelId, [FromBody] UpdateChannelRequest request, CancellationToken cancellationToken)
        => Ok(await _channels.UpdateChannelAsync(User.GetUserId(), teamId, channelId, request, cancellationToken));

    [HttpDelete("{channelId:int}")]
    public async Task<IActionResult> DeleteChannel(int teamId, int channelId, CancellationToken cancellationToken)
    {
        await _channels.DeleteChannelAsync(User.GetUserId(), teamId, channelId, cancellationToken);
        return NoContent();
    }
}

namespace FocusFlow.PL.Controllers.Community;

[ApiController]
[Authorize]
public class CommunityController : ControllerBase
{
    private readonly IPresenceService _presence;
    private readonly IVoiceChannelTracker _voice;
    private readonly ITeamAccessGuard _guard;
    private readonly ISpamLogService _spam;
    private readonly CommunityOptions _options;

    public CommunityController(IPresenceService presence, IVoiceChannelTracker voice, ITeamAccessGuard guard, ISpamLogService spam, IOptions<CommunityOptions> options)
    {
        _presence = presence;
        _voice = voice;
        _guard = guard;
        _spam = spam;
        _options = options.Value;
    }

    [HttpGet("api/community/config")]
    public IActionResult GetConfig()
        => Ok(new CommunityConfigDto(
            _options.IceServers.Select(s => new IceServerDto(s.Urls, s.Username, s.Credential)).ToList(),
            _options.MaxVoiceParticipants,
            _options.MaxMessageLength));

    [HttpGet("api/teams/{teamId:int}/members/presence")]
    public async Task<IActionResult> GetMembers(int teamId, CancellationToken cancellationToken)
        => Ok(await _presence.GetMembersAsync(User.GetUserId(), teamId, cancellationToken));

    [HttpGet("api/teams/{teamId:int}/voice")]
    public async Task<IActionResult> GetVoiceState(int teamId, CancellationToken cancellationToken)
    {
        await _guard.EnsureMemberAsync(User.GetUserId(), teamId, cancellationToken);
        return Ok(_voice.GetTeamState(teamId));
    }

    [HttpGet("api/teams/{teamId:int}/spam")]
    public async Task<IActionResult> GetSpam(int teamId, CancellationToken cancellationToken)
        => Ok(await _spam.GetOverviewAsync(User.GetUserId(), teamId, cancellationToken));

    [HttpPost("api/teams/{teamId:int}/members/{userId}/mute")]
    public async Task<IActionResult> Mute(int teamId, string userId, [FromBody] MuteMemberRequest request, CancellationToken cancellationToken)
    {
        await _spam.MuteAsync(User.GetUserId(), teamId, userId, request, cancellationToken);
        return NoContent();
    }

    [HttpPost("api/teams/{teamId:int}/members/{userId}/unmute")]
    public async Task<IActionResult> Unmute(int teamId, string userId, CancellationToken cancellationToken)
    {
        await _spam.UnmuteAsync(User.GetUserId(), teamId, userId, cancellationToken);
        return NoContent();
    }
}

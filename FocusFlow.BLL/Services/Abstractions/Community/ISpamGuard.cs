namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface ISpamGuard
{
    /// <summary>Throws when the message looks like spam. Records an incident and may mute the member.</summary>
    Task InspectAsync(TeamMember member, int channelId, string content, CancellationToken cancellationToken = default);
}

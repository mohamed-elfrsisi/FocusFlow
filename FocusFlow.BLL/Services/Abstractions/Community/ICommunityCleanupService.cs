namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface ICommunityCleanupService
{
    /// <summary>Removes the user's chat history, friendships and DMs so the account row can be deleted.</summary>
    Task PurgeUserDataAsync(string userId, CancellationToken cancellationToken = default);
}

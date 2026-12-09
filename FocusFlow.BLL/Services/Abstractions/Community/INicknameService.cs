namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface INicknameService
{
    Task<NicknameDto> GetOrCreateAsync(string userId, CancellationToken cancellationToken = default);
    Task<NicknameDto> SetAsync(string userId, SetNicknameRequest request, CancellationToken cancellationToken = default);
    /// <summary>Returns userId -> nickname for every id, assigning a generated nickname to users who have none.</summary>
    Task<IReadOnlyDictionary<string, string>> EnsureForUsersAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken = default);
}

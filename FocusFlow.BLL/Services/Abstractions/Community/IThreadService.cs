namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IThreadService
{
    Task<IReadOnlyList<ThreadDto>> GetThreadsAsync(string userId, int teamId, int channelId, CancellationToken cancellationToken = default);
    Task<ThreadDto> OpenThreadAsync(string userId, int teamId, int channelId, int messageId, OpenThreadRequest request, CancellationToken cancellationToken = default);
    Task<ThreadDto> ArchiveThreadAsync(string userId, int teamId, int channelId, int threadId, CancellationToken cancellationToken = default);
}

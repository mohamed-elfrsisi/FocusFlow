namespace FocusFlow.BLL.Services.Abstractions.Planning;

public interface ILibraryService
{
    Task<IReadOnlyList<LibraryItemDto>> GetItemsAsync(string userId, CancellationToken cancellationToken = default);
    Task<LibraryItemDto> UploadAsync(string userId, string name, FileUpload file, CancellationToken cancellationToken = default);
    Task<LibraryItemDto> RenameAsync(string userId, int itemId, RenameLibraryItemRequest request, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> DownloadAsync(string userId, int itemId, CancellationToken cancellationToken = default);
    Task DeleteAsync(string userId, int itemId, CancellationToken cancellationToken = default);
}

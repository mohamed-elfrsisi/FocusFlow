namespace FocusFlow.BLL.Services.Abstraction;

public interface ILibraryService
{
    Task<IReadOnlyList<LibraryItemDto>> GetItemsAsync(int userId, CancellationToken cancellationToken = default);
    Task<LibraryItemDto> UploadAsync(int userId, string name, FileUpload file, CancellationToken cancellationToken = default);
    Task<LibraryItemDto> RenameAsync(int userId, int itemId, RenameLibraryItemRequest request, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> DownloadAsync(int userId, int itemId, CancellationToken cancellationToken = default);
    Task DeleteAsync(int userId, int itemId, CancellationToken cancellationToken = default);
}

namespace FocusFlow.BLL.Services.Abstraction;

public interface IFileStorage
{
    Task<string> SaveLibraryFileAsync(int userId, FileUpload upload, CancellationToken cancellationToken = default);
    Task<string> SaveAvatarAsync(int userId, FileUpload upload, CancellationToken cancellationToken = default);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
    Task<FileDownloadResult?> OpenReadAsync(string relativePath, string contentType, string fileName, CancellationToken cancellationToken = default);
    string GetContentType(string fileName);
    string GetAbsolutePath(string relativePath);
}

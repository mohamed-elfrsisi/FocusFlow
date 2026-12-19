namespace FocusFlow.BLL.Services.Abstractions.Platform;

public interface IFileStorage
{
    Task<string> SaveLibraryFileAsync(string userId, FileUpload upload, CancellationToken cancellationToken = default);
    Task<string> SaveAvatarAsync(string userId, FileUpload upload, CancellationToken cancellationToken = default);
    /// <summary>Stores the profile cover banner, replacing any earlier cover of the same user.</summary>
    Task<string> SaveCoverAsync(string userId, FileUpload upload, CancellationToken cancellationToken = default);
    Task<string> SaveChatAttachmentAsync(FileUpload upload, CancellationToken cancellationToken = default);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
    Task<FileDownloadResult?> OpenReadAsync(string relativePath, string contentType, string fileName, CancellationToken cancellationToken = default);
    string GetContentType(string fileName);
    string GetAbsolutePath(string relativePath);
}

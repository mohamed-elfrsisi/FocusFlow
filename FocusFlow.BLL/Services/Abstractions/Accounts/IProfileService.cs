namespace FocusFlow.BLL.Services.Abstractions.Accounts;

public interface IProfileService
{
    Task<ProfileDto> GetProfileAsync(string userId, CancellationToken cancellationToken = default);
    Task<ProfileDto> UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<ProfileDto> UploadPictureAsync(string userId, FileUpload file, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> GetPictureAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>The profile card another user sees, including the viewer's relationship and private note.</summary>
    Task<PublicProfileDto> GetPublicProfileAsync(string viewerId, string userId, CancellationToken cancellationToken = default);

    /// <summary>Saves the viewer's private note about another user; an empty body removes it.</summary>
    Task<string?> SaveNoteAsync(string ownerId, string userId, SaveProfileNoteRequest request, CancellationToken cancellationToken = default);

    Task<ProfileDto> UploadCoverAsync(string userId, FileUpload file, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> GetCoverAsync(string userId, CancellationToken cancellationToken = default);

    Task DeleteAccountAsync(string userId, DeleteAccountRequest request, CancellationToken cancellationToken = default);
}

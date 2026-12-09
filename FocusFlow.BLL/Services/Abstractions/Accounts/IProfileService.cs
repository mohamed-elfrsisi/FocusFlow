namespace FocusFlow.BLL.Services.Abstractions.Accounts;

public interface IProfileService
{
    Task<ProfileDto> GetProfileAsync(string userId, CancellationToken cancellationToken = default);
    Task<ProfileDto> UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<ProfileDto> UploadPictureAsync(string userId, FileUpload file, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> GetPictureAsync(string userId, CancellationToken cancellationToken = default);
    Task DeleteAccountAsync(string userId, DeleteAccountRequest request, CancellationToken cancellationToken = default);
}

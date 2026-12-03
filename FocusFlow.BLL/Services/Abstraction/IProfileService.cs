namespace FocusFlow.BLL.Services.Abstraction;

public interface IProfileService
{
    Task<ProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken = default);
    Task<ProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<ProfileDto> UploadPictureAsync(int userId, FileUpload file, CancellationToken cancellationToken = default);
    Task<FileDownloadResult> GetPictureAsync(int userId, CancellationToken cancellationToken = default);
    Task DeleteAccountAsync(int userId, DeleteAccountRequest request, CancellationToken cancellationToken = default);
}

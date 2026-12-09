namespace FocusFlow.BLL.DTOs.Planning;

public record LibraryItemDto(int ItemId, string Name, string FileType, long FileSize, DateTime UploadedAt, string DownloadUrl);

namespace FocusFlow.BLL.ViewModels;

public record LibraryItemDto(int ItemId, string Name, string FileType, long FileSize, DateTime UploadedAt, string DownloadUrl);
public record RenameLibraryItemRequest(string Name);

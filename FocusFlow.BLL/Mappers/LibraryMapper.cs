namespace FocusFlow.BLL.Mappers;

public static class LibraryMapper
{
    public static LibraryItemDto ToDto(LibraryItem item) => new(
        item.ItemId,
        item.ItemName,
        item.FileType,
        item.FileSize,
        item.UploadedAt,
        $"/api/library/{item.ItemId}/download");
}

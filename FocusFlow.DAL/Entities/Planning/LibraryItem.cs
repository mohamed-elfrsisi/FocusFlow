namespace FocusFlow.DAL.Entities.Planning;

public class LibraryItem
{
    public int ItemId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }

    public User User { get; set; } = null!;
}

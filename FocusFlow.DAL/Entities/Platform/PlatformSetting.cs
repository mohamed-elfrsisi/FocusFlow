namespace FocusFlow.DAL.Entities.Platform;

public class PlatformSetting
{
    public int PlatformSettingId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedByUserId { get; set; }
}

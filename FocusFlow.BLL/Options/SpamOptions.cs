namespace FocusFlow.BLL.Options;

public class SpamOptions
{
    public int MaxMessagesPerWindow { get; set; } = 6;
    public int WindowSeconds { get; set; } = 10;
    public int MaxDuplicateMessages { get; set; } = 2;
    public int DuplicateWindowSeconds { get; set; } = 60;
    public int MaxLinks { get; set; } = 3;
    public int CapsMinLength { get; set; } = 20;
    public double CapsRatio { get; set; } = 0.7;
    public int MaxRepeatedCharacters { get; set; } = 15;
    public int StrikesBeforeMute { get; set; } = 3;
    public int StrikeWindowMinutes { get; set; } = 10;
    public int MuteMinutes { get; set; } = 10;
}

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

    /// <summary>Whole-token match, case-insensitive. Extend or replace it from configuration.</summary>
    public List<string> ProfanityWords { get; set; } = new()
    {
        "fuck", "fucking", "fucker", "motherfucker", "shit", "bullshit", "bitch", "asshole", "bastard",
        "cunt", "dick", "whore", "slut", "retard",
        "شرموط", "قحبة", "طيز", "خرا", "كس"
    };

    public int GibberishMinLength { get; set; } = 6;
    public int GibberishMinTokens { get; set; } = 2;
    public double GibberishBigramRatio { get; set; } = 0.45;
}

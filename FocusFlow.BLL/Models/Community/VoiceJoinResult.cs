namespace FocusFlow.BLL.Models.Community;

/// <summary>Left is the session the connection was in before joining (if it switched channels).</summary>
public record VoiceJoinResult(VoiceJoinStatus Status, VoiceSession? Left);

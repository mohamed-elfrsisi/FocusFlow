namespace FocusFlow.BLL.Models.Community;

public record VoiceSession(int TeamId, int ChannelId, string UserId, string UserName, string ConnectionId, bool IsMuted, bool IsSharingScreen);

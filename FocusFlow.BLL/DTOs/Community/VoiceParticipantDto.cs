namespace FocusFlow.BLL.DTOs.Community;

public record VoiceParticipantDto(string UserId, string Name, string ConnectionId, bool IsMuted, bool IsSharingScreen);

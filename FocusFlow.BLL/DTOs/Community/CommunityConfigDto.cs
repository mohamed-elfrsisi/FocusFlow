namespace FocusFlow.BLL.DTOs.Community;

public record CommunityConfigDto(IReadOnlyList<IceServerDto> IceServers, int MaxVoiceParticipants, int MaxMessageLength);

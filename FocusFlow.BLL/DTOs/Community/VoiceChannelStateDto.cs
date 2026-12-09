namespace FocusFlow.BLL.DTOs.Community;

public record VoiceChannelStateDto(int ChannelId, IReadOnlyList<VoiceParticipantDto> Participants);

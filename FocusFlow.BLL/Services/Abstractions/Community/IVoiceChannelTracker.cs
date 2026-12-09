namespace FocusFlow.BLL.Services.Abstractions.Community;

public interface IVoiceChannelTracker
{
    VoiceJoinResult Join(int teamId, int channelId, string userId, string userName, string connectionId, int maxParticipants);
    VoiceSession? Leave(string connectionId);
    VoiceSession? SetState(string connectionId, bool isMuted, bool isSharingScreen);
    VoiceSession? Find(string connectionId);
    bool ArePeers(string connectionA, string connectionB);
    IReadOnlyList<VoiceParticipantDto> GetParticipants(int channelId);
    IReadOnlyList<VoiceChannelStateDto> GetTeamState(int teamId);
    int? GetChannelOfUser(string userId);
}

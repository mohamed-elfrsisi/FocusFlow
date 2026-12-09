namespace FocusFlow.BLL.DTOs.Community;

public record CommunityMemberDto(string UserId, string Name, string? Nickname, string? AvatarUrl, string Role, bool IsOnline, int? VoiceChannelId, DateTime? MutedUntil);

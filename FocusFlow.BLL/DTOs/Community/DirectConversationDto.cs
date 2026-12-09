namespace FocusFlow.BLL.DTOs.Community;

public record DirectConversationDto(int ConversationId, string PeerId, string PeerName, string? PeerNickname, string? PeerAvatarUrl, bool PeerOnline, string? LastMessage, DateTime? LastMessageAt, int UnreadCount);

namespace FocusFlow.BLL.DTOs.Teams;

public record TeamInvitationDto(int InvitationId, int TeamId, string UserId, string Name, string Email, string Source, DateTime RequestedAt);

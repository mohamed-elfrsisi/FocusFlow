namespace FocusFlow.BLL.DTOs.Sessions;

public record SessionParticipantDto(
    string UserId,
    string Name,
    string? AvatarUrl,
    DateTime JoinedAt,
    DateTime? LeftAt,
    bool IsYou,
    bool IsHost,
    IReadOnlyList<SessionTaskDto> Tasks);

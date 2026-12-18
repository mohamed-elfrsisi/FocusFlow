namespace FocusFlow.BLL.DTOs.Sessions;

public record SessionDto(
    int SessionId,
    int? TeamId,
    string? TeamName,
    string TimerMode,
    string Status,
    string? HostUserId,
    string? HostName,
    string StartedBy,
    string StartedByName,
    DateTime StartedAt,
    bool IsHost,
    bool IsOwner,
    bool CanClose,
    TimerStateDto TimerState,
    IReadOnlyList<SessionParticipantDto> Participants,
    IReadOnlyList<TeamTaskDto> SharedTasks);

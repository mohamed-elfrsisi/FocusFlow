namespace FocusFlow.BLL.DTOs.Sessions;

public record ActiveSessionDto(int SessionId, int? TeamId, string? TeamName, string TimerMode, string Status, int ParticipantCount, DateTime StartedAt);

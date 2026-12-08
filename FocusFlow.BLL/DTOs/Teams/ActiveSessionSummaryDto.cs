namespace FocusFlow.BLL.DTOs.Teams;

public record ActiveSessionSummaryDto(int SessionId, string TimerMode, string StartedByName, DateTime StartedAt);

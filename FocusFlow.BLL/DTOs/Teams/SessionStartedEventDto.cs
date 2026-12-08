namespace FocusFlow.BLL.DTOs.Teams;

public record SessionStartedEventDto(int TeamId, string TeamName, int SessionId, string StartedByName);

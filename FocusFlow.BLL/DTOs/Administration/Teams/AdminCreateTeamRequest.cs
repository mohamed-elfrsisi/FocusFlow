namespace FocusFlow.BLL.DTOs.Administration.Teams;

public record AdminCreateTeamRequest(string TeamName, string OwnerUserId, string StudyMode, string? AccessMode);

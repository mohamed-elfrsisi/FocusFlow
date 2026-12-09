namespace FocusFlow.BLL.DTOs.Administration.Users;

public record AdminUserTeamDto(
    int TeamId,
    string TeamName,
    string Role,
    DateTime JoinedAt,
    int TotalCompleted);

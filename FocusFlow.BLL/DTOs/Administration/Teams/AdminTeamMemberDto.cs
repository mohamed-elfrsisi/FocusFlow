namespace FocusFlow.BLL.DTOs.Administration.Teams;

public record AdminTeamMemberDto(
    string UserId,
    string FullName,
    string Email,
    string Role,
    DateTime JoinedAt,
    int TotalCompleted,
    string AccountStatus);

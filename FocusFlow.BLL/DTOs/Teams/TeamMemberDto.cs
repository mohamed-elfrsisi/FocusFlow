namespace FocusFlow.BLL.DTOs.Teams;

public record TeamMemberDto(string UserId, string Name, string? AvatarUrl, string Role, DateTime JoinedAt, int TotalCompleted, int Rank);

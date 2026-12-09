namespace FocusFlow.BLL.DTOs.Teams;

public record LeaderboardEntryDto(string UserId, string Name, string? Avatar, string Role, int TotalCompleted, int Rank);

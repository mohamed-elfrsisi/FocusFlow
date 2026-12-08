namespace FocusFlow.BLL.DTOs.Sessions;

public record SessionResultDto(string UserId, string Name, int TasksCompleted, int Rank);

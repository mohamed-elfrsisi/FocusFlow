namespace FocusFlow.BLL.DTOs.Sessions;

public record SessionCloseResultDto(int SessionId, IReadOnlyList<SessionResultDto> Results);

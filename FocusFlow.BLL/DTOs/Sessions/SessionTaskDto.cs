namespace FocusFlow.BLL.DTOs.Sessions;

public record SessionTaskDto(int TaskId, string Title, string Priority, bool IsChecked, DateTime? CheckedAt);

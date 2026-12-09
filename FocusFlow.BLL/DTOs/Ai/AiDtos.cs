namespace FocusFlow.BLL.DTOs.Ai;

public record AiBreakdownRequest(string Title, string Priority, DateOnly DueDate);

public record AiSubtaskDto(string Title, int Minutes);

public record AiBreakdownDto(IReadOnlyList<AiSubtaskDto> Subtasks, string? Note);

public record AiPlanRequest(int AvailableMinutes, IReadOnlyList<AiPlanTaskDto> OpenTasks);

public record AiPlanTaskDto(string Title, string Priority, DateOnly DueDate);

public record AiPlanBlockDto(int Order, string Title, int Minutes, string Why);

public record AiDayPlanDto(IReadOnlyList<AiPlanBlockDto> Blocks, string? Note);

public record AiDashboardFactsRequest(
    int DailyTarget,
    int DailyDone,
    int WeeklyTarget,
    int WeeklyDone,
    int OpenTasks,
    int Overdue,
    int DoneToday,
    int Streak,
    int Last7,
    int Prev7,
    int? OnTimeRate,
    int LibraryCount,
    int HighOpen,
    int MediumOpen,
    int LowOpen);

public record AiTextDto(string Text);

public record AiTaskSummaryItemDto(string Title, string Priority, DateOnly DueDate, bool IsDone);

public record AiTaskSummaryRequest(IReadOnlyList<AiTaskSummaryItemDto> Tasks);

public record AiLibrarySummaryItemDto(string Name, string FileType, long FileSize, DateTime UploadedAt);

public record AiLibrarySummaryRequest(IReadOnlyList<AiLibrarySummaryItemDto> Items);

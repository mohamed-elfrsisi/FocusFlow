namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record AdminReportListDto(
    IReadOnlyList<AdminReportListItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

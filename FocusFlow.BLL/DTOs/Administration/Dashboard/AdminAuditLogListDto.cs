namespace FocusFlow.BLL.DTOs.Administration.Dashboard;

public record AdminAuditLogListDto(
    IReadOnlyList<AdminAuditLogDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

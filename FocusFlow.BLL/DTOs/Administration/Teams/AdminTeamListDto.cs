namespace FocusFlow.BLL.DTOs.Administration.Teams;

public record AdminTeamListDto(
    IReadOnlyList<AdminTeamListItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

namespace FocusFlow.BLL.DTOs.Administration.Users;

public record AdminUserListDto(
    IReadOnlyList<AdminUserListItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages);

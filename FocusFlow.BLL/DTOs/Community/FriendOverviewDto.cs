namespace FocusFlow.BLL.DTOs.Community;

public record FriendOverviewDto(IReadOnlyList<FriendDto> Friends, IReadOnlyList<FriendRequestDto> Requests);

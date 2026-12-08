namespace FocusFlow.BLL.DTOs.Teams;

public record TeamRoomDto(
    int TeamId,
    string TeamName,
    string StudyMode,
    string AccessMode,
    string Role,
    int MemberCount,
    IReadOnlyList<TeamMemberDto> Members,
    LastSessionWinnerDto? LastSessionWinner,
    ActiveSessionSummaryDto? ActiveSession,
    string? InviteLink,
    int? PendingRequestsCount,
    bool IsOwner);

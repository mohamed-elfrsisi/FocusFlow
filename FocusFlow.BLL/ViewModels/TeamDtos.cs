namespace FocusFlow.BLL.ViewModels;

public record TeamSummaryDto(int TeamId, string Name, string Role, bool HasActiveSession, int? ActiveSessionId, int MemberCount);
public record CreateTeamRequest(string TeamName, string StudyMode);
public record TeamSearchResultDto(int TeamId, string TeamName, int MemberCount);
public record InvitePreviewDto(int TeamId, string TeamName, string AccessMode);
public record JoinResultDto(string Status, int TeamId);
public record AccessModeRequest(string AccessMode);
public record TeamMemberDto(string UserId, string Name, string? AvatarUrl, string Role, DateTime JoinedAt, int TotalCompleted, int Rank);
public record LastSessionWinnerDto(string UserId, string Name, int TasksCompleted);
public record ActiveSessionSummaryDto(int SessionId, string TimerMode, string StartedByName, DateTime StartedAt);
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
public record TeamInvitationDto(int InvitationId, int TeamId, string UserId, string Name, string Email, string Source, DateTime RequestedAt);
public record MessageDto(int MessageId, int TeamId, string SenderId, string SenderName, string Content, DateTime SentAt);
public record SendMessageRequest(string Content);
public record TeamTaskDto(int TeamTaskId, int TeamId, string Title, string Priority, bool IsDone, DateTime CreatedAt, DateTime? CompletedAt);
public record CreateTeamTaskRequest(string Title, string Priority);
public record UpdateTeamTaskRequest(string? Title, string? Priority, bool? IsDone);
public record LeaderboardEntryDto(string UserId, string Name, string? Avatar, string Role, int TotalCompleted, int Rank);
public record SessionStartedEventDto(int TeamId, string TeamName, int SessionId, string StartedByName);

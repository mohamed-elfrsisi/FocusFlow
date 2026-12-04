namespace FocusFlow.BLL.ViewModels;

public record CreateSessionRequest(
    string TimerMode,
    int? FocusMinutes,
    int? BreakMinutes,
    int? LongBreakMinutes,
    int? TeamId,
    List<int>? TaskIds);

public record TimerStateDto(string Mode, string Phase, int PhaseDurationSec, int ElapsedSec, DateTime ServerNowUtc, bool IsPaused);
public record SessionTaskDto(int TaskId, string Title, string Priority, bool IsChecked, DateTime? CheckedAt);
public record SessionParticipantDto(
    string UserId,
    string Name,
    string? AvatarUrl,
    DateTime JoinedAt,
    DateTime? LeftAt,
    bool IsYou,
    bool IsHost,
    IReadOnlyList<SessionTaskDto> Tasks);
public record SessionDto(
    int SessionId,
    int? TeamId,
    string? TeamName,
    string TimerMode,
    string Status,
    string? HostUserId,
    string? HostName,
    string StartedBy,
    string StartedByName,
    DateTime StartedAt,
    bool IsHost,
    bool CanClose,
    TimerStateDto TimerState,
    IReadOnlyList<SessionParticipantDto> Participants,
    IReadOnlyList<TeamTaskDto> SharedTasks);
public record AddSessionTaskRequest(string? Title, string? Priority, DateOnly? DueDate, int? TaskId);
public record CheckSessionTaskRequest(bool IsChecked);
public record TimerActionRequest(string Action);
public record SessionResultDto(string UserId, string Name, int TasksCompleted, int Rank);
public record SessionCloseResultDto(int SessionId, IReadOnlyList<SessionResultDto> Results);
public record ActiveSessionDto(int SessionId, int? TeamId, string? TeamName, string TimerMode, string Status, int ParticipantCount, DateTime StartedAt);
public record PhaseChangedDto(string Phase, string Message);

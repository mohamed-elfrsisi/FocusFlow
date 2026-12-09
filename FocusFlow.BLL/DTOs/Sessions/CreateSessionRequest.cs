namespace FocusFlow.BLL.DTOs.Sessions;

public record CreateSessionRequest(
    string TimerMode,
    int? FocusMinutes,
    int? BreakMinutes,
    int? LongBreakMinutes,
    int? TeamId,
    List<int>? TaskIds);

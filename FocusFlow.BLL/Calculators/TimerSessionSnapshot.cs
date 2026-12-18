namespace FocusFlow.BLL.Calculators;

public record TimerSessionSnapshot(
    TimerMode Mode,
    SessionPhase Phase,
    int FocusMinutes,
    int BreakMinutes,
    int LongBreakMinutes,
    DateTime PhaseStartedAt,
    int CompletedFocusCycles,
    bool IsPaused,
    int PausedElapsedSeconds,
    DateTime StartedAt,
    string? LastActionByUserId = null,
    string? LastAction = null,
    DateTime? LastActionAt = null)
{
    public static TimerSessionSnapshot FromEntity(FocusSession session) => new(
        session.TimerMode,
        session.CurrentPhase,
        session.FocusMinutes,
        session.BreakMinutes,
        session.LongBreakMinutes,
        session.PhaseStartedAt,
        session.CompletedFocusCycles,
        session.IsPaused,
        session.PausedElapsedSeconds,
        session.StartedAt,
        session.LastTimerActionByUserId,
        session.LastTimerAction,
        session.LastTimerActionAt);

    public void ApplyTo(FocusSession session)
    {
        session.CurrentPhase = Phase;
        session.PhaseStartedAt = PhaseStartedAt;
        session.CompletedFocusCycles = CompletedFocusCycles;
        session.IsPaused = IsPaused;
        session.PausedElapsedSeconds = PausedElapsedSeconds;
        session.LastTimerActionByUserId = LastActionByUserId;
        session.LastTimerAction = LastAction;
        session.LastTimerActionAt = LastActionAt;
    }
}

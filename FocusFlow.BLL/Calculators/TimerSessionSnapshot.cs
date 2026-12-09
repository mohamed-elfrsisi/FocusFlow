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
    DateTime StartedAt)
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
        session.StartedAt);

    public void ApplyTo(FocusSession session)
    {
        session.CurrentPhase = Phase;
        session.PhaseStartedAt = PhaseStartedAt;
        session.CompletedFocusCycles = CompletedFocusCycles;
        session.IsPaused = IsPaused;
        session.PausedElapsedSeconds = PausedElapsedSeconds;
    }
}

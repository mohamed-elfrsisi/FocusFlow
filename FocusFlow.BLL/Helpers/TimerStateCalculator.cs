namespace FocusFlow.BLL.Helpers;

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

public record TimerAdvanceResult(
    TimerSessionSnapshot Snapshot,
    TimerStateDto State,
    IReadOnlyList<SessionPhase> PhaseTransitions);

public static class TimerStateCalculator
{
    public static TimerAdvanceResult Advance(TimerSessionSnapshot input, DateTime nowUtc)
    {
        var snapshot = input;
        var transitions = new List<SessionPhase>();

        if (snapshot.Mode == TimerMode.Pomodoro && !snapshot.IsPaused)
        {
            var elapsed = CalculateElapsedSeconds(snapshot, nowUtc);
            var guard = 0;
            while (elapsed >= PhaseDurationSeconds(snapshot) && guard++ < 1000)
            {
                var duration = PhaseDurationSeconds(snapshot);
                var nextStart = snapshot.PhaseStartedAt.AddSeconds(duration);
                elapsed -= duration;

                if (snapshot.Phase == SessionPhase.Focus)
                {
                    snapshot = snapshot with
                    {
                        CompletedFocusCycles = snapshot.CompletedFocusCycles + 1
                    };
                    var nextPhase = snapshot.CompletedFocusCycles % 4 == 0
                        ? SessionPhase.LongBreak
                        : SessionPhase.Break;
                    snapshot = snapshot with
                    {
                        Phase = nextPhase,
                        PhaseStartedAt = nextStart,
                        PausedElapsedSeconds = 0
                    };
                }
                else
                {
                    snapshot = snapshot with
                    {
                        Phase = SessionPhase.Focus,
                        PhaseStartedAt = nextStart,
                        PausedElapsedSeconds = 0
                    };
                }

                transitions.Add(snapshot.Phase);
            }
        }

        var state = BuildState(snapshot, nowUtc);
        return new TimerAdvanceResult(snapshot, state, transitions);
    }

    public static TimerSessionSnapshot Pause(TimerSessionSnapshot snapshot, DateTime nowUtc)
    {
        if (snapshot.IsPaused)
        {
            return snapshot;
        }

        return snapshot with
        {
            IsPaused = true,
            PausedElapsedSeconds = (int)Math.Floor(CalculateElapsedSeconds(snapshot, nowUtc)),
            PhaseStartedAt = nowUtc
        };
    }

    public static TimerSessionSnapshot Resume(TimerSessionSnapshot snapshot, DateTime nowUtc)
    {
        if (!snapshot.IsPaused)
        {
            return snapshot;
        }

        return snapshot with
        {
            IsPaused = false,
            PhaseStartedAt = nowUtc
        };
    }

    public static TimerSessionSnapshot SkipBreak(TimerSessionSnapshot snapshot, DateTime nowUtc)
    {
        if (snapshot.Phase == SessionPhase.Focus)
        {
            return snapshot;
        }

        return snapshot with
        {
            Phase = SessionPhase.Focus,
            PhaseStartedAt = nowUtc,
            IsPaused = false,
            PausedElapsedSeconds = 0
        };
    }

    public static TimerStateDto BuildState(TimerSessionSnapshot snapshot, DateTime nowUtc)
    {
        var duration = snapshot.Mode == TimerMode.Normal ? 0 : PhaseDurationSeconds(snapshot);
        var elapsed = (int)Math.Floor(Math.Max(0, CalculateElapsedSeconds(snapshot, nowUtc)));
        if (snapshot.Mode == TimerMode.Normal)
        {
            elapsed = (int)Math.Floor(Math.Max(0, CalculateElapsedSeconds(snapshot, nowUtc)));
        }

        return new TimerStateDto(
            snapshot.Mode.ToString(),
            snapshot.Phase.ToString(),
            duration,
            elapsed,
            nowUtc,
            snapshot.IsPaused);
    }

    public static int PhaseDurationSeconds(TimerSessionSnapshot snapshot) => snapshot.Phase switch
    {
        SessionPhase.Focus => snapshot.FocusMinutes * 60,
        SessionPhase.Break => snapshot.BreakMinutes * 60,
        SessionPhase.LongBreak => snapshot.LongBreakMinutes * 60,
        _ => 0
    };

    public static double CalculateElapsedSeconds(TimerSessionSnapshot snapshot, DateTime nowUtc)
    {
        if (snapshot.IsPaused)
        {
            return Math.Max(0, snapshot.PausedElapsedSeconds);
        }

        var delta = (nowUtc - snapshot.PhaseStartedAt).TotalSeconds;
        return Math.Max(0, snapshot.PausedElapsedSeconds + delta);
    }

    public static string PhaseMessage(SessionPhase phase) => phase switch
    {
        SessionPhase.Break => "Time for a break.",
        SessionPhase.LongBreak => "Time for a long break.",
        _ => "Break is over. Back to focus."
    };
}

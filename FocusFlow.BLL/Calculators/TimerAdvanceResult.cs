namespace FocusFlow.BLL.Calculators;

public record TimerAdvanceResult(
    TimerSessionSnapshot Snapshot,
    TimerStateDto State,
    IReadOnlyList<SessionPhase> PhaseTransitions);

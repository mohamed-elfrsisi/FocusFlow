namespace FocusFlow.BLL.DTOs.Sessions;

/// <summary>
/// Live timer state. The last-action fields say who touched the timer last and
/// what he did, so every participant sees who paused or resumed it. The name is
/// resolved by the client from the session's participant list.
/// </summary>
public record TimerStateDto(
    string Mode,
    string Phase,
    int PhaseDurationSec,
    int ElapsedSec,
    DateTime ServerNowUtc,
    bool IsPaused,
    string? LastActionByUserId = null,
    string? LastAction = null,
    DateTime? LastActionAt = null);

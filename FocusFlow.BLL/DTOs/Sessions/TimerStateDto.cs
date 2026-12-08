namespace FocusFlow.BLL.DTOs.Sessions;

public record TimerStateDto(string Mode, string Phase, int PhaseDurationSec, int ElapsedSec, DateTime ServerNowUtc, bool IsPaused);

namespace FocusFlow.DAL.Entities.Sessions;

public class FocusSession
{
    public int SessionId { get; set; }
    public string StartedBy { get; set; } = string.Empty;
    public int? TeamId { get; set; }
    public TimerMode TimerMode { get; set; }
    public int FocusMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    public int LongBreakMinutes { get; set; } = 15;
    public SessionStatus Status { get; set; } = SessionStatus.Active;
    public SessionPhase CurrentPhase { get; set; } = SessionPhase.Focus;
    public DateTime PhaseStartedAt { get; set; }
    public int CompletedFocusCycles { get; set; }
    public bool IsPaused { get; set; }
    public int PausedElapsedSeconds { get; set; }
    public string? HostUserId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public string? LastTimerActionByUserId { get; set; }
    public string? LastTimerAction { get; set; }
    public DateTime? LastTimerActionAt { get; set; }

    public User StartedByUser { get; set; } = null!;
    public User? HostUser { get; set; }
    public User? LastTimerActionByUser { get; set; }
    public Team? Team { get; set; }
    public ICollection<SessionParticipant> Participants { get; set; } = new List<SessionParticipant>();
}

namespace FocusFlow.DAL.Entities.Sessions;

public class SessionParticipant
{
    public int ParticipantId { get; set; }
    public int SessionId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
    public int TasksCompleted { get; set; }
    public int? SessionRank { get; set; }

    public FocusSession Session { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<SessionTask> SessionTasks { get; set; } = new List<SessionTask>();
}

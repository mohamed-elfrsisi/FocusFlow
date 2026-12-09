namespace FocusFlow.DAL.Entities.Sessions;

public class SessionTask
{
    public int ParticipantId { get; set; }
    public int TaskId { get; set; }
    public bool IsChecked { get; set; }
    public DateTime? CheckedAt { get; set; }

    public SessionParticipant Participant { get; set; } = null!;
    public TaskItem Task { get; set; } = null!;
}

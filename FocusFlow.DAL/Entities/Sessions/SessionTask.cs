namespace FocusFlow.DAL.Entities.Sessions;

public class SessionTask
{
    public int ParticipantId { get; set; }
    public int TaskId { get; set; }
    public bool IsChecked { get; set; }
    public DateTime? CheckedAt { get; set; }
    public string? AssignedByUserId { get; set; }
    public TaskAssignmentStatus? AssignmentStatus { get; set; }
    public TaskPriority? MemberPriority { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? RespondedAt { get; set; }

    public SessionParticipant Participant { get; set; } = null!;
    public TaskItem Task { get; set; } = null!;
    public User? AssignedBy { get; set; }
}

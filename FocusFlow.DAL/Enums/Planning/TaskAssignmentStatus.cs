namespace FocusFlow.DAL.Enums.Planning;

/// <summary>
/// Where an assigned task stands. A null status means the task was never
/// assigned to anyone: it is a plain shared task in the team box, or a task
/// the participant added to his own box.
/// </summary>
public enum TaskAssignmentStatus
{
    Pending,
    Accepted,
    Rejected
}

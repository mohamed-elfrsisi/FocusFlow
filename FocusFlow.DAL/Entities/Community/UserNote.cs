namespace FocusFlow.DAL.Entities.Community;

/// <summary>
/// A private note one user keeps about another, shown only on the owner's view of that
/// person's profile. It is never visible to the person it is about.
/// </summary>
public class UserNote
{
    public int UserNoteId { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string TargetUserId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }

    public User Owner { get; set; } = null!;
    public User TargetUser { get; set; } = null!;
}

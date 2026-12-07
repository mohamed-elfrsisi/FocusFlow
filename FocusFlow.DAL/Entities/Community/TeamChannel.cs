namespace FocusFlow.DAL.Entities.Community;

/// <summary>A text or voice channel inside a team, optionally grouped under a category.</summary>
public class TeamChannel
{
    public int ChannelId { get; set; }
    public int TeamId { get; set; }
    public int? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Topic { get; set; }
    public ChannelType Type { get; set; }
    public int Position { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public ChannelCategory? Category { get; set; }
    public ICollection<ChannelMessage> Messages { get; set; } = new List<ChannelMessage>();
    public ICollection<ChannelThread> Threads { get; set; } = new List<ChannelThread>();
}

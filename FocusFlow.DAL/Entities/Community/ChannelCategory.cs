namespace FocusFlow.DAL.Entities.Community;

public class ChannelCategory
{
    public int CategoryId { get; set; }
    public int TeamId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public DateTime CreatedAt { get; set; }

    public Team Team { get; set; } = null!;
    public ICollection<TeamChannel> Channels { get; set; } = new List<TeamChannel>();
}

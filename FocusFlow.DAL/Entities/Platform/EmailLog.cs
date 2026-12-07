namespace FocusFlow.DAL.Entities.Platform;

public class EmailLog
{
    public int EmailLogId { get; set; }
    public string ToEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = "Sent";
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; }
}

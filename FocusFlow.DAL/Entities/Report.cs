namespace FocusFlow.DAL.Entities;

public class Report
{
    public int ReportId { get; set; }
    public string ReporterId { get; set; } = string.Empty;
    public string TargetType { get; set; } = "Message";
    public int TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public string? ResolutionNote { get; set; }
    public string? ResolvedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

namespace FocusFlow.BLL.DTOs.Moderation;

public record SubmitReportRequest(string TargetType, int TargetId, string Reason, string? Details);

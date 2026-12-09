namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record ModerationActionRequest(string Action, string Reason, string? ViolationType, bool? IsStrike);

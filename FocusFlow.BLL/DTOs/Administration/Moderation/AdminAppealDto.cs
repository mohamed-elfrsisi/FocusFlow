namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record AdminAppealDto(
    int ModerationAppealId,
    string UserId,
    string UserName,
    string UserEmail,
    string Target,
    string Reason,
    string Status,
    DateTime CreatedAt,
    string? ReviewedBy,
    DateTime? ReviewedAt,
    string? DecisionReason);

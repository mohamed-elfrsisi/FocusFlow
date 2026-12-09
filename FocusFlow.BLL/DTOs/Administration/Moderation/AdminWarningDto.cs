namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record AdminWarningDto(
    int UserWarningId,
    string UserId,
    string UserName,
    string UserEmail,
    int WarningNumber,
    string ViolationType,
    bool IsStrike,
    string Reason,
    string Status,
    string IssuedBy,
    DateTime IssuedAt);

namespace FocusFlow.BLL.DTOs.Administration.Users;

public record AdminUserWarningDto(
    int UserWarningId,
    int WarningNumber,
    string ViolationType,
    bool IsStrike,
    string Reason,
    string Status,
    string IssuedBy,
    DateTime IssuedAt,
    string? EvidenceReference);

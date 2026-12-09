namespace FocusFlow.BLL.DTOs.Moderation;

public record SubmitAppealRequest(int? WarningId, int? RestrictionId, string Reason);

namespace FocusFlow.BLL.DTOs.Administration.Moderation;

public record AdminModerationQueueDto(
    IReadOnlyList<AdminReportListItemDto> Reports,
    IReadOnlyList<AdminWarningDto> Warnings,
    IReadOnlyList<AdminRestrictionDto> Restrictions,
    IReadOnlyList<AdminAppealDto> Appeals);

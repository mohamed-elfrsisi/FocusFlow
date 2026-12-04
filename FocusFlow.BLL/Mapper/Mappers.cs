namespace FocusFlow.BLL.Mapper;

public static class ApiUrls
{
    public static string? Avatar(string userId, string? profileImage)
        => string.IsNullOrWhiteSpace(profileImage) ? null : $"/api/profile/picture/{userId}";
}

public static class TaskMapper
{
    public static TaskDto ToDto(TaskItem task) => new(
        task.TaskId,
        task.Title,
        task.Priority.ToString(),
        task.DueDate,
        task.IsDone,
        task.CompletedAt,
        task.CreatedAt);
}

public static class GoalMapper
{
    public static GoalDto ToDto(Goal goal) => new(goal.GoalType.ToString(), goal.TargetTasks);
}

public static class LibraryMapper
{
    public static LibraryItemDto ToDto(LibraryItem item) => new(
        item.ItemId,
        item.ItemName,
        item.FileType,
        item.FileSize,
        item.UploadedAt,
        $"/api/library/{item.ItemId}/download");
}

public static class ProfileMapper
{
    public static ProfileDto ToDto(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        ApiUrls.Avatar(user.UserId, user.ProfileImage),
        user.EmailNotificationsEnabled);

    public static UserDto ToUserDto(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        ApiUrls.Avatar(user.UserId, user.ProfileImage),
        user.EmailVerified,
        user.Role.ToString());

    public static AdminUserDto ToAdminUserDto(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        ApiUrls.Avatar(user.UserId, user.ProfileImage),
        user.Role.ToString(),
        user.IsActive,
        user.EmailVerified,
        user.CreatedAt,
        user.LastLoginAt,
        user.LastActiveAt);
}

public static class NotificationMapper
{
    public static NotificationDto ToDto(Notification notification) => new(
        notification.NotificationId,
        notification.NotifType.ToString(),
        notification.Message,
        notification.ReferenceId,
        notification.IsRead,
        notification.CreatedAt);
}

public static class TeamMapper
{
    public static TeamTaskDto ToDto(TeamTask task) => new(
        task.TeamTaskId,
        task.TeamId,
        task.Title,
        task.Priority.ToString(),
        task.IsDone,
        task.CreatedAt,
        task.CompletedAt);

    public static MessageDto ToDto(TeamMessage message) => new(
        message.MessageId,
        message.TeamId,
        message.SenderId,
        message.Sender?.FullName ?? string.Empty,
        message.Content,
        message.SentAt);

    public static TeamInvitationDto ToDto(TeamInvitation invitation) => new(
        invitation.InvitationId,
        invitation.TeamId,
        invitation.UserId,
        invitation.User?.FullName ?? string.Empty,
        invitation.User?.Email ?? string.Empty,
        invitation.Source.ToString(),
        invitation.RequestedAt);

    public static TeamMemberDto ToMemberDto(TeamMember member, int rank) => new(
        member.UserId,
        member.User?.FullName ?? string.Empty,
        ApiUrls.Avatar(member.UserId, member.User?.ProfileImage),
        member.Role.ToString(),
        member.JoinedAt,
        member.TotalCompleted,
        rank);

    public static LeaderboardEntryDto ToLeaderboardDto(TeamMember member, int rank) => new(
        member.UserId,
        member.User?.FullName ?? string.Empty,
        ApiUrls.Avatar(member.UserId, member.User?.ProfileImage),
        member.Role.ToString(),
        member.TotalCompleted,
        rank);
}

public static class AdminMapper
{
    public static AdminAuditLogDto ToAuditDto(AuditLog log) => new(
        log.AuditLogId,
        log.AdminEmail,
        log.Action,
        log.TargetType,
        log.TargetId,
        log.Details,
        log.CreatedAt);

    public static AdminReportListItemDto ToReportDto(
        Report report,
        string reporterName,
        string? reportedUserName,
        string? teamName) => new(
        report.ReportId,
        report.TargetType.ToString(),
        report.Reason,
        report.Status.ToString(),
        reporterName,
        reportedUserName,
        report.TeamId,
        teamName,
        report.MessageId,
        report.CreatedAt,
        report.ReviewedAt,
        report.AdminDecision);

    public static AdminWarningDto ToWarningDto(UserWarning warning, string userName, string userEmail, string issuedBy) => new(
        warning.UserWarningId,
        warning.UserId,
        userName,
        userEmail,
        warning.WarningNumber,
        warning.ViolationType.ToString(),
        warning.IsStrike,
        warning.Reason,
        warning.Status.ToString(),
        issuedBy,
        warning.IssuedAt);

    public static AdminUserWarningDto ToUserWarningDto(UserWarning warning, string issuedBy) => new(
        warning.UserWarningId,
        warning.WarningNumber,
        warning.ViolationType.ToString(),
        warning.IsStrike,
        warning.Reason,
        warning.Status.ToString(),
        issuedBy,
        warning.IssuedAt,
        warning.EvidenceReference);
}

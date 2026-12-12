namespace FocusFlow.BLL.Mappers;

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
        message.SentAt,
        message.AttachmentUrl,
        message.AttachmentName,
        message.AttachmentKind);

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

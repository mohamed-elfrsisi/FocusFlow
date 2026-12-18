namespace FocusFlow.BLL.Mappers;

public static class CommunityMapper
{
    public static ChannelDto ToDto(TeamChannel channel) => new(
        channel.ChannelId, channel.TeamId, channel.CategoryId, channel.Name, channel.Topic, channel.Type.ToString(), channel.Position);

    public static IReadOnlyList<ReactionDto> ToReactions(IEnumerable<MessageReaction> reactions)
        => reactions
            .GroupBy(r => r.Emoji)
            .OrderBy(g => g.Min(r => r.ReactionId))
            .Select(g => new ReactionDto(g.Key, g.Select(r => r.UserId).Distinct().ToList()))
            .ToList();

    public static IReadOnlyList<ReactionDto> ToReactions(IEnumerable<DirectMessageReaction> reactions)
        => reactions
            .GroupBy(r => r.Emoji)
            .OrderBy(g => g.Min(r => r.ReactionId))
            .Select(g => new ReactionDto(g.Key, g.Select(r => r.UserId).Distinct().ToList()))
            .ToList();

    public static ChannelMessageDto ToDto(ChannelMessage message, ChannelThread? startedThread = null, int replyCount = 0)
    {
        IReadOnlyList<ReactionDto> reactions = message.IsDeleted
            ? Array.Empty<ReactionDto>()
            : ToReactions(message.Reactions);
        return new ChannelMessageDto(
            message.MessageId,
            message.ChannelId,
            message.ThreadId,
            message.SenderId,
            message.Sender?.FullName ?? string.Empty,
            ApiUrls.Avatar(message.SenderId, message.Sender?.ProfileImage),
            message.IsDeleted ? string.Empty : message.Content,
            message.CreatedAt,
            message.EditedAt,
            message.IsDeleted,
            reactions,
            startedThread?.ThreadId,
            replyCount,
            message.IsDeleted ? null : message.AttachmentUrl,
            message.IsDeleted ? null : message.AttachmentName,
            message.IsDeleted ? null : message.AttachmentKind);
    }

    public static ThreadDto ToDto(ChannelThread thread, int replyCount) => new(
        thread.ThreadId, thread.ChannelId, thread.RootMessageId, thread.Title, thread.CreatedById,
        thread.CreatedBy?.FullName ?? string.Empty, thread.CreatedAt, thread.LastActivityAt, replyCount, thread.IsArchived);

    public static DirectMessageDto ToDto(DirectMessage message, string recipientId) => new(
        message.DirectMessageId, message.ConversationId, message.SenderId, message.Sender?.FullName ?? string.Empty,
        recipientId, message.IsDeleted ? string.Empty : message.Content, message.SentAt, message.ReadAt,
        ApiUrls.Avatar(message.SenderId, message.Sender?.ProfileImage), message.EditedAt, message.IsDeleted,
        message.IsDeleted ? Array.Empty<ReactionDto>() : ToReactions(message.Reactions),
        message.IsDeleted ? null : message.AttachmentUrl,
        message.IsDeleted ? null : message.AttachmentName,
        message.IsDeleted ? null : message.AttachmentKind);
}

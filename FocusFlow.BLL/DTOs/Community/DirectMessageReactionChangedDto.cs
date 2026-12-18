namespace FocusFlow.BLL.DTOs.Community;

public record DirectMessageReactionChangedDto(
    int DirectMessageId,
    int ConversationId,
    string SenderId,
    string RecipientId,
    IReadOnlyList<ReactionDto> Reactions);

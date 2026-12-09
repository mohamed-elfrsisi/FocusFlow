namespace FocusFlow.BLL.DTOs.Community;

public record ReactionDto(string Emoji, IReadOnlyList<string> UserIds);

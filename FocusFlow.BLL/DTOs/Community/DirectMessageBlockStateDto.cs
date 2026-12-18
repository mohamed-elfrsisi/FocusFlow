namespace FocusFlow.BLL.DTOs.Community;

/// <summary>
/// Who has blocked whom in a direct message conversation.
/// The two sides are reported separately because the DM view treats them differently:
/// "I blocked this person" offers Unblock, "this person blocked me" only disables the composer.
/// </summary>
public record DirectMessageBlockStateDto(bool BlockedByMe, bool BlockedMe);

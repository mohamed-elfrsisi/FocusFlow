namespace FocusFlow.BLL.DTOs.Accounts;

/// <summary>Text of the private note the viewer keeps about another user. Empty removes it.</summary>
public record SaveProfileNoteRequest(string? Body);

namespace FocusFlow.BLL.DTOs.Community;

public record IceServerDto(IReadOnlyList<string> Urls, string? Username, string? Credential);

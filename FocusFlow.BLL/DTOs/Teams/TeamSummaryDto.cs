namespace FocusFlow.BLL.DTOs.Teams;

public record TeamSummaryDto(int TeamId, string Name, string Role, bool HasActiveSession, int? ActiveSessionId, int MemberCount);

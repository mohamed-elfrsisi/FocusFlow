namespace FocusFlow.BLL.DTOs.Community;

public record SpamOverviewDto(IReadOnlyList<SpamIncidentDto> Incidents, IReadOnlyList<MutedMemberDto> MutedMembers);

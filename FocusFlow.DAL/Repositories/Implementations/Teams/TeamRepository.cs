namespace FocusFlow.DAL.Repositories.Implementations.Teams;

public class TeamRepository : GenericRepository<Team>, ITeamRepository
{
    public TeamRepository(FocusFlowDbContext context) : base(context)
    {
    }

    public Task<List<TeamMember>> GetMembershipsForUserAsync(string userId, CancellationToken cancellationToken = default)
        => Context.TeamMembers.AsNoTracking()
            .Include(m => m.Team)
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.Team.TeamName)
            .ToListAsync(cancellationToken);

    public Task<Team?> GetWithOwnerAsync(int teamId, CancellationToken cancellationToken = default)
        => Set.Include(t => t.Owner).FirstOrDefaultAsync(t => t.TeamId == teamId, cancellationToken);

    public Task<Team?> GetWithMembersAsync(int teamId, CancellationToken cancellationToken = default)
        => Set.Include(t => t.Owner)
            .Include(t => t.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(t => t.TeamId == teamId, cancellationToken);

    public Task<List<TeamMember>> GetMembersAsync(int teamId, CancellationToken cancellationToken = default)
        => Context.TeamMembers.AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.JoinedAt)
            .ToListAsync(cancellationToken);

    public Task<TeamMember?> GetMembershipAsync(int teamId, string userId, CancellationToken cancellationToken = default)
        => Context.TeamMembers.Include(m => m.Team).FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, cancellationToken);

    public Task<List<Team>> SearchAsync(string name, CancellationToken cancellationToken = default)
    {
        var term = name.Trim().ToLower();
        return Set.AsNoTracking()
            .Where(t => t.TeamName.ToLower().Contains(term))
            .OrderBy(t => t.TeamName)
            .Take(20)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsNameTakenAsync(string name, CancellationToken cancellationToken = default)
    {
        var term = name.Trim().ToLower();
        return Set.AnyAsync(t => t.TeamName.ToLower() == term, cancellationToken);
    }

    public Task<Team?> GetByJoinTokenAsync(string joinToken, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(t => t.JoinToken == joinToken, cancellationToken);

    public Task<List<TeamInvitation>> GetPendingInvitationsAsync(int teamId, CancellationToken cancellationToken = default)
        => Context.TeamInvitations.AsNoTracking()
            .Include(i => i.User)
            .Where(i => i.TeamId == teamId && i.Status == InvitationStatus.Pending)
            .OrderBy(i => i.RequestedAt)
            .ToListAsync(cancellationToken);

    public Task<TeamInvitation?> GetInvitationAsync(int teamId, int invitationId, CancellationToken cancellationToken = default)
        => Context.TeamInvitations.Include(i => i.User)
            .FirstOrDefaultAsync(i => i.TeamId == teamId && i.InvitationId == invitationId, cancellationToken);

    public Task<TeamInvitation?> GetPendingInvitationAsync(int teamId, string userId, CancellationToken cancellationToken = default)
        => Context.TeamInvitations.FirstOrDefaultAsync(i => i.TeamId == teamId && i.UserId == userId && i.Status == InvitationStatus.Pending, cancellationToken);

    public async Task<List<TeamMessage>> GetMessagesAsync(int teamId, int? beforeId, int limit, CancellationToken cancellationToken = default)
    {
        var query = Context.TeamMessages.AsNoTracking()
            .Include(m => m.Sender)
            .Where(m => m.TeamId == teamId);

        if (beforeId.HasValue)
        {
            query = query.Where(m => m.MessageId < beforeId.Value);
        }

        var messages = await query.OrderByDescending(m => m.MessageId)
            .Take(Math.Clamp(limit, 1, 100))
            .ToListAsync(cancellationToken);

        messages.Reverse();
        return messages;
    }

    public Task<TeamMessage?> GetMessageAsync(int messageId, CancellationToken cancellationToken = default)
        => Context.TeamMessages.Include(m => m.Sender).FirstOrDefaultAsync(m => m.MessageId == messageId, cancellationToken);

    public Task<List<TeamTask>> GetTasksAsync(int teamId, CancellationToken cancellationToken = default)
        => Context.TeamTasks.AsNoTracking()
            .Include(t => t.AssignedTo)
            .Include(t => t.AssignedBy)
            .Where(t => t.TeamId == teamId)
            .OrderBy(t => t.Priority)
            .ThenBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<TeamTask?> GetTaskAsync(int teamId, int teamTaskId, CancellationToken cancellationToken = default)
        => Context.TeamTasks
            .Include(t => t.AssignedTo)
            .Include(t => t.AssignedBy)
            .FirstOrDefaultAsync(t => t.TeamId == teamId && t.TeamTaskId == teamTaskId, cancellationToken);

    public Task<int> CountMembersAsync(int teamId, CancellationToken cancellationToken = default)
        => Context.TeamMembers.CountAsync(m => m.TeamId == teamId, cancellationToken);

    public Task<List<TeamMember>> GetLeaderboardAsync(int teamId, CancellationToken cancellationToken = default)
        => Context.TeamMembers.AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.TeamId == teamId)
            .OrderByDescending(m => m.TotalCompleted)
            .ThenBy(m => m.JoinedAt)
            .ToListAsync(cancellationToken);

    public Task<List<TeamMember>> GetEarliestMembersAsync(int teamId, string? excludeUserId, CancellationToken cancellationToken = default)
        => Context.TeamMembers.AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.TeamId == teamId && (excludeUserId == null || m.UserId != excludeUserId))
            .OrderBy(m => m.JoinedAt)
            .ThenBy(m => m.TeamMemberId)
            .ToListAsync(cancellationToken);

    public Task<List<TeamMember>> GetMembershipsWithTeamsAsync(string userId, CancellationToken cancellationToken = default)
        => Context.TeamMembers.AsNoTracking()
            .Include(m => m.Team)
            .Where(m => m.UserId == userId)
            .ToListAsync(cancellationToken);
}

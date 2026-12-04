namespace FocusFlow.BLL.Services.Implementation;

public class AdminTeamService : IAdminTeamService
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditLogWriter _audit;
    private readonly IClock _clock;

    public AdminTeamService(IUnitOfWork uow, IAuditLogWriter audit, IClock clock)
    {
        _uow = uow;
        _audit = audit;
        _clock = clock;
    }

    public async Task<AdminTeamListDto> GetTeamsAsync(
        string? search,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (safePage, safeSize, skip) = AdminHelpers.Paging(page, pageSize);
        var query = _uow.Teams.Query().AsNoTracking().Include(t => t.Owner).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t => t.TeamName.Contains(term)
                || t.Owner.FullName.Contains(term)
                || t.Owner.Email.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status.Equals("Locked", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => t.IsLocked);
            }
            else if (status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => !t.IsLocked && !t.IsOwnerless);
            }
            else if (status.Equals("Ownerless", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(t => t.IsOwnerless);
            }
        }

        var total = await query.CountAsync(cancellationToken);
        var teams = await query.OrderByDescending(t => t.CreatedAt).Skip(skip).Take(safeSize).ToListAsync(cancellationToken);
        var items = new List<AdminTeamListItemDto>();

        foreach (var team in teams)
        {
            items.Add(await BuildListItemAsync(team, cancellationToken));
        }

        return new AdminTeamListDto(items, total, safePage, safeSize, AdminHelpers.TotalPages(total, safeSize));
    }

    public async Task<AdminTeamDetailDto> GetTeamAsync(int teamId, CancellationToken cancellationToken = default)
    {
        var team = await _uow.Teams.Query().AsNoTracking()
            .Include(t => t.Owner)
            .Include(t => t.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(t => t.TeamId == teamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        var memberCount = team.Members.Count;
        var messageCount = await _uow.TeamMessages.CountAsync(m => m.TeamId == teamId, cancellationToken);
        var tasks = await _uow.TeamTasks.Query().AsNoTracking().Where(t => t.TeamId == teamId).ToListAsync(cancellationToken);
        var completedTasks = tasks.Count(t => t.IsDone);
        var studyMinutes = await AdminHelpers.TeamStudyMinutesAsync(_uow, teamId, null, null, _clock.UtcNow, cancellationToken);

        var reports = await _uow.Reports.Query().AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.ReportedUser)
            .Include(r => r.Team)
            .Where(r => r.TeamId == teamId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(25)
            .ToListAsync(cancellationToken);

        var auditHistory = await _uow.AuditLogs.Query().AsNoTracking()
            .Where(a => a.TargetType == "Team" && a.TargetId == teamId.ToString())
            .OrderByDescending(a => a.CreatedAt)
            .Take(25)
            .ToListAsync(cancellationToken);

        var bannedIds = await ActiveBanUserIdsAsync(cancellationToken);
        var members = team.Members
            .OrderBy(m => m.JoinedAt)
            .ThenBy(m => m.TeamMemberId)
            .Select(m => new AdminTeamMemberDto(
                m.UserId,
                m.User.FullName,
                m.User.Email,
                m.Role.ToString(),
                m.JoinedAt,
                m.TotalCompleted,
                AdminStatus.Resolve(m.User.IsActive, bannedIds.Contains(m.UserId))))
            .ToList();

        return new AdminTeamDetailDto(
            team.TeamId,
            team.TeamName,
            team.StudyMode.ToString(),
            team.AccessMode.ToString(),
            team.Owner.FullName,
            team.Owner.Email,
            team.CreatedAt,
            team.IsLocked,
            team.LockReason,
            team.IsOwnerless,
            memberCount,
            messageCount,
            Math.Round(studyMinutes / 60.0, 1),
            completedTasks,
            tasks.Count,
            reports.Count,
            members,
            reports.Select(r => AdminMapper.ToReportDto(r, r.Reporter?.FullName ?? "Unknown", r.ReportedUser?.FullName, r.Team?.TeamName)).ToList(),
            auditHistory.Select(AdminMapper.ToAuditDto).ToList());
    }

    public async Task<AdminTeamDetailDto> LockAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var team = await LoadTeamAsync(teamId, cancellationToken);

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        team.IsLocked = true;
        team.LockReason = text;
        team.LockedAt = _clock.UtcNow;
        _uow.Teams.Update(team);
        await _audit.WriteAsync(admin.UserId, admin.Email, "team.lock", "Team", team.TeamId.ToString(),
            $"Locked {team.TeamName}. Reason: {text}", cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task<AdminTeamDetailDto> UnlockAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var team = await LoadTeamAsync(teamId, cancellationToken);

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        team.IsLocked = false;
        team.LockReason = null;
        team.LockedAt = null;
        _uow.Teams.Update(team);
        await _audit.WriteAsync(admin.UserId, admin.Email, "team.unlock", "Team", team.TeamId.ToString(),
            $"Unlocked {team.TeamName}. Reason: {text}", cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task<AdminTeamDetailDto> TransferOwnershipAsync(string adminUserId, int teamId, AdminTransferOwnershipRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);
        var team = await _uow.Teams.Query()
            .Include(t => t.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(t => t.TeamId == teamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");

        var newOwner = team.Members.FirstOrDefault(m => m.UserId == request.NewOwnerUserId)
            ?? throw new NotFoundException("The selected user is not a member of this team.");

        if (!newOwner.User.IsActive)
        {
            throw new ConflictException("A suspended or banned member cannot own a team.", "owner_inactive");
        }

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

        foreach (var member in team.Members.Where(m => m.Role == TeamRole.Owner))
        {
            member.Role = TeamRole.Member;
            _uow.TeamMembers.Update(member);
        }

        newOwner.Role = TeamRole.Owner;
        team.OwnerId = newOwner.UserId;
        team.IsOwnerless = false;
        _uow.TeamMembers.Update(newOwner);
        _uow.Teams.Update(team);

        await _audit.WriteAsync(admin.UserId, admin.Email, "team.ownership.transfer", "Team", team.TeamId.ToString(),
            $"Transferred ownership of {team.TeamName} to {newOwner.User.FullName}. Reason: {text}", cancellationToken);

        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task DeleteTeamAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var team = await LoadTeamAsync(teamId, cancellationToken);

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

        var reports = await _uow.Reports.FindAsync(r => r.TeamId == teamId, cancellationToken);
        foreach (var report in reports)
        {
            report.TeamId = null;
            _uow.Reports.Update(report);
        }

        var cases = await _uow.ModerationCases.FindAsync(c => c.TeamId == teamId, cancellationToken);
        foreach (var moderationCase in cases)
        {
            moderationCase.TeamId = null;
            _uow.ModerationCases.Update(moderationCase);
        }

        _uow.Teams.Remove(team);
        await _audit.WriteAsync(admin.UserId, admin.Email, "team.delete", "Team", team.TeamId.ToString(),
            $"Deleted team {team.TeamName}. Reason: {text}. Moderation reports were preserved.", cancellationToken);

        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<AdminTeamListItemDto> BuildListItemAsync(Team team, CancellationToken cancellationToken)
    {
        var memberCount = await _uow.TeamMembers.CountAsync(m => m.TeamId == team.TeamId, cancellationToken);
        var messageCount = await _uow.TeamMessages.CountAsync(m => m.TeamId == team.TeamId, cancellationToken);
        var completedTasks = await _uow.TeamTasks.CountAsync(t => t.TeamId == team.TeamId && t.IsDone, cancellationToken);
        var reportCount = await _uow.Reports.CountAsync(r => r.TeamId == team.TeamId, cancellationToken);
        var studyMinutes = await AdminHelpers.TeamStudyMinutesAsync(_uow, team.TeamId, null, null, _clock.UtcNow, cancellationToken);

        var status = team.IsOwnerless ? "Ownerless" : team.IsLocked ? "Locked" : "Active";

        return new AdminTeamListItemDto(
            team.TeamId,
            team.TeamName,
            team.Owner.FullName,
            team.Owner.Email,
            memberCount,
            team.CreatedAt,
            messageCount,
            Math.Round(studyMinutes / 60.0, 1),
            completedTasks,
            reportCount,
            status);
    }

    private async Task<List<string>> ActiveBanUserIdsAsync(CancellationToken cancellationToken)
        => await _uow.UserRestrictions.Query().AsNoTracking()
            .Where(r => r.IsActive && r.Type == RestrictionType.Ban)
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

    private async Task<Team> LoadTeamAsync(int teamId, CancellationToken cancellationToken)
        => await _uow.Teams.GetByIdAsync(teamId, cancellationToken)
           ?? throw new NotFoundException("Team not found.");

    private async Task<User> LoadActiveAdminAsync(string adminUserId, CancellationToken cancellationToken)
    {
        var admin = await _uow.Users.GetByIdAsync(adminUserId, cancellationToken)
            ?? throw new ForbiddenException("Only an active admin may perform this action.");

        if (!admin.IsActive)
        {
            throw new ConflictException("Your account is suspended.", "account_suspended");
        }

        if (admin.Role != UserRole.Admin)
        {
            throw new ForbiddenException("Only an active admin may perform this action.", "forbidden");
        }

        return admin;
    }
}

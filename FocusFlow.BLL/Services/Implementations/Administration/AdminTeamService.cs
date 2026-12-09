namespace FocusFlow.BLL.Services.Implementations.Administration;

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

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            team.IsLocked = true;
            team.LockReason = text;
            team.LockedAt = _clock.UtcNow;
            _uow.Teams.Update(team);
            await _audit.WriteAsync(admin.UserId, admin.Email, "team.lock", "Team", team.TeamId.ToString(),
                $"Locked {team.TeamName}. Reason: {text}", ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);
        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task<AdminTeamDetailDto> UnlockAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var team = await LoadTeamAsync(teamId, cancellationToken);

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            team.IsLocked = false;
            team.LockReason = null;
            team.LockedAt = null;
            _uow.Teams.Update(team);
            await _audit.WriteAsync(admin.UserId, admin.Email, "team.unlock", "Team", team.TeamId.ToString(),
                $"Unlocked {team.TeamName}. Reason: {text}", ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);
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

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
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
                $"Transferred ownership of {team.TeamName} to {newOwner.User.FullName}. Reason: {text}", ct);

            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);
        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task<AdminTeamDetailDto> CreateTeamAsync(string adminUserId, AdminCreateTeamRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var name = InputValidator.RequiredText(request.TeamName, "Team name", 3, 80);
        var studyMode = InputValidator.StudyMode(request.StudyMode);
        var accessMode = string.IsNullOrWhiteSpace(request.AccessMode)
            ? AccessMode.Closed
            : Enum.TryParse<AccessMode>(request.AccessMode.Trim(), true, out var parsed)
                ? parsed
                : throw new ValidationException("Access mode must be Open or Closed.", new { field = "accessMode" });

        if (await _uow.Teams.IsNameTakenAsync(name, cancellationToken))
        {
            throw new ConflictException("A team with this name already exists.", "team_name_taken");
        }

        var owner = await _uow.Users.GetByIdAsync(request.OwnerUserId?.Trim() ?? string.Empty, cancellationToken)
            ?? throw new NotFoundException("Selected owner user was not found.");
        if (!owner.IsActive)
        {
            throw new ConflictException("A suspended or banned user cannot own a team.", "owner_inactive");
        }

        var teamId = await _uow.ExecuteInTransactionAsync(async ct =>
        {
            var team = new Team
            {
                TeamName = name,
                OwnerId = owner.UserId,
                StudyMode = studyMode,
                AccessMode = accessMode,
                JoinToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant(),
                CreatedAt = _clock.UtcNow
            };
            await _uow.Teams.AddAsync(team, ct);
            await _uow.SaveChangesAsync(ct);

            await _uow.TeamMembers.AddAsync(new TeamMember
            {
                TeamId = team.TeamId,
                UserId = owner.UserId,
                Role = TeamRole.Owner,
                JoinedAt = _clock.UtcNow,
                TotalCompleted = 0
            }, ct);
            await _audit.WriteAsync(admin.UserId, admin.Email, "team.create", "Team", team.TeamId.ToString(),
                $"Created team {team.TeamName} with owner {owner.Email}.", ct);
            await _uow.SaveChangesAsync(ct);
            return team.TeamId;
        }, cancellationToken);

        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task<AdminTeamDetailDto> UpdateTeamAsync(string adminUserId, int teamId, AdminUpdateTeamRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var name = InputValidator.RequiredText(request.TeamName, "Team name", 3, 80);
        var studyMode = InputValidator.StudyMode(request.StudyMode);
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);
        if (!Enum.TryParse<AccessMode>(request.AccessMode?.Trim(), true, out var accessMode))
        {
            throw new ValidationException("Access mode must be Open or Closed.", new { field = "accessMode" });
        }

        var team = await LoadTeamAsync(teamId, cancellationToken);
        if (!string.Equals(team.TeamName, name, StringComparison.OrdinalIgnoreCase)
            && await _uow.Teams.IsNameTakenAsync(name, cancellationToken))
        {
            throw new ConflictException("A team with this name already exists.", "team_name_taken");
        }

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            team.TeamName = name;
            team.StudyMode = studyMode;
            team.AccessMode = accessMode;
            _uow.Teams.Update(team);
            await _audit.WriteAsync(admin.UserId, admin.Email, "team.update", "Team", team.TeamId.ToString(),
                $"Updated team {team.TeamName} ({studyMode}, {accessMode}). Reason: {reason}", ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task<AdminTeamDetailDto> AddMemberAsync(string adminUserId, int teamId, AdminTeamMemberRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);
        var team = await LoadTeamAsync(teamId, cancellationToken);
        var target = await _uow.Users.GetByIdAsync(request.UserId?.Trim() ?? string.Empty, cancellationToken)
            ?? throw new NotFoundException("User not found.");
        if (!target.IsActive)
        {
            throw new ConflictException("A suspended or banned user cannot be added to a team.", "user_inactive");
        }

        var existing = await _uow.Teams.GetMembershipAsync(teamId, target.UserId, cancellationToken);
        if (existing is not null)
        {
            throw new ConflictException("User is already a member of this team.", "already_member");
        }

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            await _uow.TeamMembers.AddAsync(new TeamMember
            {
                TeamId = teamId,
                UserId = target.UserId,
                Role = TeamRole.Member,
                JoinedAt = _clock.UtcNow,
                TotalCompleted = 0
            }, ct);
            await _audit.WriteAsync(admin.UserId, admin.Email, "team.member.add", "Team", team.TeamId.ToString(),
                $"Added {target.Email} to {team.TeamName}. Reason: {reason}", ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task<AdminTeamDetailDto> RemoveMemberAsync(string adminUserId, int teamId, string targetUserId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var team = await LoadTeamAsync(teamId, cancellationToken);
        var membership = await _uow.Teams.GetMembershipAsync(teamId, targetUserId, cancellationToken)
            ?? throw new NotFoundException("Member not found in this team.");

        if (team.OwnerId == targetUserId || membership.Role == TeamRole.Owner)
        {
            throw new ConflictException("Transfer team ownership before removing the current owner.", "cannot_remove_owner");
        }

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            _uow.TeamMembers.Remove(membership);
            await _audit.WriteAsync(admin.UserId, admin.Email, "team.member.remove", "Team", team.TeamId.ToString(),
                $"Removed user {targetUserId} from {team.TeamName}. Reason: {text}", ct);
            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);

        return await GetTeamAsync(teamId, cancellationToken);
    }

    public async Task DeleteTeamAsync(string adminUserId, int teamId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var team = await LoadTeamAsync(teamId, cancellationToken);

        await _uow.ExecuteInTransactionAsync(async ct =>
        {
            var reports = await _uow.Reports.FindAsync(r => r.TeamId == teamId, ct);
            foreach (var report in reports)
            {
                report.TeamId = null;
                _uow.Reports.Update(report);
            }

            var cases = await _uow.ModerationCases.FindAsync(c => c.TeamId == teamId, ct);
            foreach (var moderationCase in cases)
            {
                moderationCase.TeamId = null;
                _uow.ModerationCases.Update(moderationCase);
            }

            _uow.Teams.Remove(team);
            await _audit.WriteAsync(admin.UserId, admin.Email, "team.delete", "Team", team.TeamId.ToString(),
                $"Deleted team {team.TeamName}. Reason: {text}. Moderation reports were preserved.", ct);

            await _uow.SaveChangesAsync(ct);
        }, cancellationToken);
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

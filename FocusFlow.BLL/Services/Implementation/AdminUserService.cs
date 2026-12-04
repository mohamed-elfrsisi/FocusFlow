namespace FocusFlow.BLL.Services.Implementation;

public class AdminUserService : IAdminUserService
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditLogWriter _audit;
    private readonly IClock _clock;

    public AdminUserService(IUnitOfWork uow, IAuditLogWriter audit, IClock clock)
    {
        _uow = uow;
        _audit = audit;
        _clock = clock;
    }

    public async Task<AdminUserListDto> GetUsersAsync(
        string? search,
        string? role,
        string? status,
        string? sort,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (safePage, safeSize, skip) = AdminHelpers.Paging(page, pageSize);
        var bannedIds = await ActiveBanUserIdsAsync(cancellationToken);
        var suspendedIds = await AdminHelpers.ActiveRestrictionUserIdsAsync(
            _uow, RestrictionType.Suspension, _clock.UtcNow, cancellationToken);

        var query = _uow.Users.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => u.FullName.Contains(term) || u.Email.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<UserRole>(role, true, out var parsedRole))
        {
            query = query.Where(u => u.Role == parsedRole);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (status.Equals("Banned", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(u => bannedIds.Contains(u.UserId));
            }
            else if (status.Equals("Suspended", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(u => suspendedIds.Contains(u.UserId));
            }
            else if (status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(u => u.IsActive);
            }
        }

        query = sort switch
        {
            "oldest" => query.OrderBy(u => u.CreatedAt),
            "name" => query.OrderBy(u => u.FullName),
            "lastlogin" => query.OrderByDescending(u => u.LastLoginAt),
            _ => query.OrderByDescending(u => u.CreatedAt)
        };

        var total = await query.CountAsync(cancellationToken);
        var users = await query.Skip(skip).Take(safeSize).ToListAsync(cancellationToken);

        var items = await BuildListItemsAsync(users, bannedIds, cancellationToken);
        return new AdminUserListDto(items, total, safePage, safeSize, AdminHelpers.TotalPages(total, safeSize));
    }

    public async Task<AdminUserDetailDto> GetUserAsync(string targetUserId, CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.GetByIdAsync(targetUserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var bannedIds = await ActiveBanUserIdsAsync(cancellationToken);
        var isBanned = bannedIds.Contains(user.UserId);
        var now = _clock.UtcNow;

        var memberships = await _uow.TeamMembers.Query().AsNoTracking()
            .Include(m => m.Team)
            .Where(m => m.UserId == user.UserId)
            .OrderBy(m => m.JoinedAt)
            .ToListAsync(cancellationToken);

        var messageCount = await _uow.TeamMessages.CountAsync(m => m.SenderId == user.UserId, cancellationToken);
        var completedTasks = await _uow.Tasks.CountAsync(t => t.UserId == user.UserId && t.IsDone, cancellationToken);
        var pendingTasks = await _uow.Tasks.CountAsync(t => t.UserId == user.UserId && !t.IsDone, cancellationToken);

        var completedAt = await _uow.Tasks.Query().AsNoTracking()
            .Where(t => t.UserId == user.UserId && t.IsDone && t.CompletedAt != null)
            .Select(t => t.CompletedAt!.Value)
            .ToListAsync(cancellationToken);
        var activeDays = completedAt.Select(d => d.Date).Distinct().Count();

        var studyMinutes = await AdminHelpers.UserStudyMinutesAsync(_uow, user.UserId, null, null, now, cancellationToken);

        var warnings = await _uow.UserWarnings.Query().AsNoTracking()
            .Where(w => w.UserId == user.UserId)
            .OrderByDescending(w => w.IssuedAt)
            .ToListAsync(cancellationToken);

        var issuerIds = warnings.Select(w => w.IssuedByUserId).Distinct().ToList();
        var issuers = await _uow.Users.Query().AsNoTracking()
            .Where(u => issuerIds.Contains(u.UserId))
            .Select(u => new { u.UserId, u.FullName })
            .ToDictionaryAsync(u => u.UserId, u => u.FullName, cancellationToken);

        var reports = await _uow.Reports.Query().AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.ReportedUser)
            .Include(r => r.Team)
            .Where(r => r.ReportedUserId == user.UserId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(25)
            .ToListAsync(cancellationToken);

        var auditHistory = await _uow.AuditLogs.Query().AsNoTracking()
            .Where(a => a.TargetId == user.UserId || a.AdminUserId == user.UserId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(25)
            .ToListAsync(cancellationToken);

        var activeWarnings = warnings.Where(w => w.Status == WarningStatus.Active).ToList();

        return new AdminUserDetailDto(
            user.UserId,
            user.FullName,
            user.Email,
            ApiUrls.Avatar(user.UserId, user.ProfileImage),
            user.Role.ToString(),
            AdminStatus.Resolve(user.IsActive, isBanned),
            user.IsActive,
            user.EmailVerified,
            user.CreatedAt,
            user.LastLoginAt,
            user.LastActiveAt,
            memberships.Count,
            messageCount,
            reports.Count,
            activeWarnings.Count,
            activeWarnings.Count(w => w.IsStrike),
            completedTasks,
            pendingTasks,
            Math.Round(studyMinutes / 60.0, 1),
            activeDays,
            memberships.Select(m => new AdminUserTeamDto(m.TeamId, m.Team.TeamName, m.Role.ToString(), m.JoinedAt, m.TotalCompleted)).ToList(),
            warnings.Select(w => AdminMapper.ToUserWarningDto(w, issuers.GetValueOrDefault(w.IssuedByUserId) ?? "System")).ToList(),
            reports.Select(r => AdminMapper.ToReportDto(r, r.Reporter?.FullName ?? "Unknown", r.ReportedUser?.FullName, r.Team?.TeamName)).ToList(),
            auditHistory.Select(AdminMapper.ToAuditDto).ToList());
    }

    public async Task<AdminUserDto> CreateUserAsync(string adminUserId, AdminCreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var fullName = InputValidator.RequiredText(request.FullName, "Full name", 2, 100);
        var email = InputValidator.NormalizeEmail(InputValidator.Email(request.Email));
        InputValidator.Password(request.Password);
        var role = ParseRole(request.Role);

        if (await _uow.Users.GetByEmailAsync(email, cancellationToken) is not null)
        {
            throw new ConflictException("An account with this email already exists.", "email_taken");
        }

        var now = _clock.UtcNow;
        var user = new User
        {
            FullName = fullName,
            Email = email,
            EmailVerified = true,
            EmailVerifiedAt = now,
            Role = role,
            IsActive = true,
            EmailNotificationsEnabled = true,
            CreatedAt = now
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, request.Password);

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        await _uow.Users.AddAsync(user, cancellationToken);
        await _audit.WriteAsync(admin.UserId, admin.Email, "user.create", "User", user.UserId,
            $"Created {user.Email} with role {role}.", cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ProfileMapper.ToAdminUserDto(user);
    }

    public async Task<AdminUserDto> UpdateUserAsync(string adminUserId, string targetUserId, AdminUpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var target = await LoadUserAsync(targetUserId, cancellationToken);
        var fullName = InputValidator.RequiredText(request.FullName, "Full name", 2, 100);

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        target.FullName = fullName;
        target.EmailNotificationsEnabled = request.EmailNotificationsEnabled;
        await _audit.WriteAsync(admin.UserId, admin.Email, "user.update", "User", target.UserId,
            $"Updated permitted account fields for {target.Email}.", cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ProfileMapper.ToAdminUserDto(target);
    }

    public async Task<AdminUserDto> SetRoleAsync(string adminUserId, string targetUserId, AdminRoleRequest request, CancellationToken cancellationToken = default)
    {
        var role = ParseRole(request.Role);
        return role == UserRole.Admin
            ? await PromoteAsync(adminUserId, targetUserId, cancellationToken)
            : await DemoteAsync(adminUserId, targetUserId, cancellationToken);
    }

    public async Task<AdminUserDto> PromoteAsync(string adminUserId, string targetUserId, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var target = await LoadUserAsync(targetUserId, cancellationToken);

        if (target.Role == UserRole.Admin)
        {
            throw new ConflictException("This account is already an admin.", "already_admin");
        }

        if (!target.IsActive)
        {
            throw new ConflictException("A suspended or banned account cannot be promoted.", "account_suspended");
        }

        if (!target.EmailVerified)
        {
            throw new ConflictException("Only an email-verified account can be promoted.", "email_not_verified");
        }

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        target.Role = UserRole.Admin;
        await _audit.WriteAsync(admin.UserId, admin.Email, "user.promote", "User", target.UserId,
            $"Promoted {target.Email} to Admin.", cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ProfileMapper.ToAdminUserDto(target);
    }

    public async Task<AdminUserDto> DemoteAsync(string adminUserId, string targetUserId, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var target = await LoadUserAsync(targetUserId, cancellationToken);

        if (target.Role != UserRole.Admin)
        {
            throw new ConflictException("This account is not an admin.", "not_admin");
        }

        var remainingAdmins = await _uow.Users.CountAsync(
            u => u.Role == UserRole.Admin && u.IsActive && u.UserId != target.UserId,
            cancellationToken);
        if (remainingAdmins == 0)
        {
            throw new ConflictException("At least one active admin must remain.", "last_admin");
        }

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        target.Role = UserRole.User;
        await _audit.WriteAsync(admin.UserId, admin.Email, "user.demote", "User", target.UserId,
            $"Demoted {target.Email} to User.", cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ProfileMapper.ToAdminUserDto(target);
    }

    public async Task<AdminUserDto> SuspendAsync(string adminUserId, string targetUserId, AdminSuspendRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var target = await LoadUserAsync(targetUserId, cancellationToken);
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);

        await GuardSelfAndLastAdminAsync(admin, target, cancellationToken);

        var now = _clock.UtcNow;
        var expires = request.Days is > 0 ? now.AddDays(request.Days.Value) : (DateTime?)null;

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

        foreach (var existing in await _uow.UserRestrictions.FindAsync(
                     r => r.UserId == target.UserId && r.Type == RestrictionType.Suspension && r.IsActive,
                     cancellationToken))
        {
            existing.IsActive = false;
            existing.RevokedAt = now;
            existing.RevokedByUserId = admin.UserId;
            _uow.UserRestrictions.Update(existing);
        }

        target.IsActive = false;
        await _uow.UserRestrictions.AddAsync(new UserRestriction
        {
            UserId = target.UserId,
            Type = RestrictionType.Suspension,
            Reason = reason,
            IssuedByUserId = admin.UserId,
            IssuedAt = now,
            ExpiresAt = expires,
            IsActive = true
        }, cancellationToken);

        await QueueNotificationAsync(target.UserId,
            $"Your account has been suspended. Reason: {reason}", cancellationToken);

        await _audit.WriteAsync(admin.UserId, admin.Email, "user.suspend", "User", target.UserId,
            $"Suspended {target.Email}. Reason: {reason}", cancellationToken);

        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ProfileMapper.ToAdminUserDto(target);
    }

    public async Task<AdminUserDto> BanAsync(string adminUserId, string targetUserId, AdminBanRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var target = await LoadUserAsync(targetUserId, cancellationToken);
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);

        await GuardSelfAndLastAdminAsync(admin, target, cancellationToken);

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);
        await ApplyBanAsync(admin, target, reason, null, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ProfileMapper.ToAdminUserDto(target);
    }

    public async Task<AdminUserDto> RestoreAsync(string adminUserId, string targetUserId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var target = await LoadUserAsync(targetUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var now = _clock.UtcNow;

        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

        var restrictions = await _uow.UserRestrictions.FindAsync(
            r => r.UserId == target.UserId && r.IsActive, cancellationToken);
        foreach (var restriction in restrictions)
        {
            restriction.IsActive = false;
            restriction.RevokedAt = now;
            restriction.RevokedByUserId = admin.UserId;
            _uow.UserRestrictions.Update(restriction);
        }

        target.IsActive = true;
        await QueueNotificationAsync(target.UserId,
            $"Your account access has been restored. Reason: {text}", cancellationToken);

        await _audit.WriteAsync(admin.UserId, admin.Email, "user.restore", "User", target.UserId,
            $"Restored {target.Email}. Reason: {text}", cancellationToken);

        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ProfileMapper.ToAdminUserDto(target);
    }

    public async Task DeleteUserAsync(string adminUserId, string targetUserId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var target = await LoadUserAsync(targetUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);

        await GuardSelfAndLastAdminAsync(admin, target, cancellationToken);

        var now = _clock.UtcNow;
        await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

        if (target.Role == UserRole.Admin && target.IsActive)
        {
            target.Role = UserRole.User;
        }

        var previousEmail = target.Email;
        target.IsActive = false;
        target.FullName = "Deleted user";
        target.Email = $"deleted+{target.UserId}@deleted.local";
        target.ProfileImage = null;
        target.PasswordHash = new PasswordHasher<User>().HashPassword(target, Guid.NewGuid().ToString("N"));
        target.EmailNotificationsEnabled = false;

        await _audit.WriteAsync(admin.UserId, admin.Email, "user.delete", "User", target.UserId,
            $"Anonymized account {previousEmail} under retention policy. Reason: {text}", cancellationToken);

        await _uow.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task ApplyBanAsync(User adminUser, User target, string reason, int? reportId, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;

        foreach (var existing in await _uow.UserRestrictions.FindAsync(
                     r => r.UserId == target.UserId && r.IsActive, cancellationToken))
        {
            existing.IsActive = false;
            existing.RevokedAt = now;
            existing.RevokedByUserId = adminUser.UserId;
            _uow.UserRestrictions.Update(existing);
        }

        target.IsActive = false;
        await _uow.UserRestrictions.AddAsync(new UserRestriction
        {
            UserId = target.UserId,
            Type = RestrictionType.Ban,
            Reason = reason,
            ReportId = reportId,
            IssuedByUserId = adminUser.UserId,
            IssuedAt = now,
            IsActive = true
        }, cancellationToken);

        var ownedTeams = await _uow.Teams.Query()
            .Include(t => t.Members).ThenInclude(m => m.User)
            .Where(t => t.OwnerId == target.UserId)
            .ToListAsync(cancellationToken);

        foreach (var team in ownedTeams)
        {
            var eligible = OwnershipPolicy.SelectEarliestEligible(
                team.Members.OrderBy(m => m.JoinedAt).ThenBy(m => m.TeamMemberId),
                m => m.UserId,
                m => m.UserId != target.UserId && m.User is { IsActive: true },
                target.UserId);

            if (eligible is null)
            {
                team.IsOwnerless = true;
                team.IsLocked = true;
                team.LockReason = $"Owner banned and no eligible member was available. {reason}";
                team.LockedAt = now;
                _uow.Teams.Update(team);

                await _audit.WriteAsync(adminUser.UserId, adminUser.Email, "team.ownerless", "Team", team.TeamId.ToString(),
                    $"Team {team.TeamName} frozen because banned owner {target.Email} had no eligible successor.", cancellationToken);
                continue;
            }

            foreach (var member in team.Members.Where(m => m.Role == TeamRole.Owner))
            {
                member.Role = TeamRole.Member;
                _uow.TeamMembers.Update(member);
            }

            eligible.Role = TeamRole.Owner;
            team.OwnerId = eligible.UserId;
            team.IsOwnerless = false;
            _uow.TeamMembers.Update(eligible);
            _uow.Teams.Update(team);

            await _audit.WriteAsync(adminUser.UserId, adminUser.Email, "team.ownership.transfer", "Team", team.TeamId.ToString(),
                $"Transferred ownership of {team.TeamName} from banned {target.Email} to {eligible.UserId}.", cancellationToken);

            await QueueNotificationAsync(eligible.UserId,
                $"You are now the owner of team {team.TeamName}.", cancellationToken);
        }

        await QueueNotificationAsync(target.UserId,
            $"Your account has been banned. Reason: {reason}", cancellationToken);

        await _audit.WriteAsync(adminUser.UserId, adminUser.Email, "user.ban", "User", target.UserId,
            $"Banned {target.Email}. Reason: {reason}", cancellationToken);
    }

    private async Task QueueNotificationAsync(string userId, string message, CancellationToken cancellationToken)
    {
        await _uow.Notifications.AddAsync(new Notification
        {
            UserId = userId,
            NotifType = NotificationType.Announcement,
            Message = message,
            IsRead = false,
            IsEmailed = false,
            CreatedAt = _clock.UtcNow
        }, cancellationToken);
    }

    private async Task GuardSelfAndLastAdminAsync(User admin, User target, CancellationToken cancellationToken)
    {
        if (admin.UserId == target.UserId)
        {
            throw new ConflictException("You cannot perform this action on your own account.", "self_action");
        }

        if (target.Role == UserRole.Admin && target.IsActive)
        {
            var remaining = await _uow.Users.CountAsync(
                u => u.Role == UserRole.Admin && u.IsActive && u.UserId != target.UserId,
                cancellationToken);
            if (remaining == 0)
            {
                throw new ConflictException("At least one active admin must remain.", "last_admin");
            }
        }
    }

    private async Task<List<string>> ActiveBanUserIdsAsync(CancellationToken cancellationToken)
        => await _uow.UserRestrictions.Query().AsNoTracking()
            .Where(r => r.IsActive && r.Type == RestrictionType.Ban)
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

    private async Task<List<AdminUserListItemDto>> BuildListItemsAsync(
        IReadOnlyList<User> users,
        IReadOnlyCollection<string> bannedIds,
        CancellationToken cancellationToken)
    {
        var ids = users.Select(u => u.UserId).ToList();
        var teamCounts = await _uow.TeamMembers.Query().AsNoTracking()
            .Where(m => ids.Contains(m.UserId))
            .GroupBy(m => m.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var messageCounts = await _uow.TeamMessages.Query().AsNoTracking()
            .Where(m => ids.Contains(m.SenderId))
            .GroupBy(m => m.SenderId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var reportCounts = await _uow.Reports.Query().AsNoTracking()
            .Where(r => r.ReportedUserId != null && ids.Contains(r.ReportedUserId))
            .GroupBy(r => r.ReportedUserId!)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var warnings = await _uow.UserWarnings.Query().AsNoTracking()
            .Where(w => ids.Contains(w.UserId) && w.Status == WarningStatus.Active)
            .Select(w => new { w.UserId, w.IsStrike })
            .ToListAsync(cancellationToken);
        var warningCounts = warnings.GroupBy(w => w.UserId).ToDictionary(g => g.Key, g => g.Count());
        var strikeCounts = warnings.GroupBy(w => w.UserId).ToDictionary(g => g.Key, g => g.Count(w => w.IsStrike));

        var bannedSet = bannedIds.ToHashSet(StringComparer.Ordinal);
        return users.Select(u => new AdminUserListItemDto(
            u.UserId,
            u.FullName,
            u.Email,
            u.Role.ToString(),
            AdminStatus.Resolve(u.IsActive, bannedSet.Contains(u.UserId)),
            u.CreatedAt,
            u.LastLoginAt,
            teamCounts.GetValueOrDefault(u.UserId),
            messageCounts.GetValueOrDefault(u.UserId),
            reportCounts.GetValueOrDefault(u.UserId),
            warningCounts.GetValueOrDefault(u.UserId),
            strikeCounts.GetValueOrDefault(u.UserId))).ToList();
    }

    private static UserRole ParseRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return UserRole.User;
        }

        if (!Enum.TryParse<UserRole>(role, true, out var parsed))
        {
            throw new ValidationException("Role must be User or Admin.");
        }

        return parsed;
    }

    private async Task<User> LoadUserAsync(string userId, CancellationToken cancellationToken)
        => await _uow.Users.GetByIdAsync(userId, cancellationToken)
           ?? throw new NotFoundException("User not found.");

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

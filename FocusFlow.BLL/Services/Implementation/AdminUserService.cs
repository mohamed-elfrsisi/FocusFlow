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

    public async Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var since = _clock.UtcNow.AddDays(-30);
        var total = await _uow.Users.CountAsync(_ => true, cancellationToken);
        var active = await _uow.Users.CountAsync(u => u.IsActive, cancellationToken);
        var admins = await _uow.Users.CountAsync(u => u.Role == UserRole.Admin && u.IsActive, cancellationToken);
        var recent = await _uow.Users.CountAsync(u => u.CreatedAt >= since, cancellationToken);
        var auditCount = await _uow.AuditLogs.CountAsync(_ => true, cancellationToken);
        return new AdminOverviewDto(total, active, admins, recent, auditCount);
    }

    public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(string? search, CancellationToken cancellationToken = default)
    {
        var query = _uow.Users.Query();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => u.FullName.Contains(term) || u.Email.Contains(term));
        }
        var users = await query.OrderByDescending(u => u.CreatedAt).Take(200).ToListAsync(cancellationToken);
        return users.Select(ProfileMapper.ToAdminUserDto).ToList();
    }

    public async Task<IReadOnlyList<AdminAuditLogDto>> GetAuditLogsAsync(CancellationToken cancellationToken = default)
    {
        var logs = await _uow.AuditLogs.Query().OrderByDescending(a => a.CreatedAt).Take(50).ToListAsync(cancellationToken);
        return logs.Select(a => new AdminAuditLogDto(a.AuditLogId, a.AdminEmail, a.Action, a.TargetType, a.TargetId, a.Details, a.CreatedAt)).ToList();
    }

    public async Task<AdminUserDto> PromoteAsync(int adminUserId, int targetUserId, CancellationToken cancellationToken = default)
    {
        try
        {
            var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
            var target = await _uow.Users.GetByIdAsync(targetUserId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            if (target.Role == UserRole.Admin)
            {
                throw new ConflictException("This account is already an admin.", "already_admin");
            }

            if (!target.IsActive)
            {
                throw new ConflictException("A suspended account cannot be promoted.", "account_suspended");
            }

            if (!target.EmailVerified)
            {
                throw new ConflictException("Only an email-verified account can be promoted.", "email_not_verified");
            }

            await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

            target.Role = UserRole.Admin;
            await _audit.WriteAsync(
                admin.UserId,
                admin.Email,
                "user.promote",
                "User",
                target.UserId.ToString(),
                $"Promoted {target.Email} to Admin.",
                cancellationToken);

            await _uow.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ProfileMapper.ToAdminUserDto(target);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    public async Task<AdminUserDto> DemoteAsync(int adminUserId, int targetUserId, CancellationToken cancellationToken = default)
    {
        try
        {
            var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
            var target = await _uow.Users.GetByIdAsync(targetUserId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            if (target.Role != UserRole.Admin)
            {
                throw new ConflictException("This account is not an admin.", "not_admin");
            }

            var remainingActiveAdmins = await _uow.Users.CountAsync(
                u => u.Role == UserRole.Admin && u.IsActive && u.UserId != target.UserId,
                cancellationToken);

            if (remainingActiveAdmins == 0)
            {
                throw new ConflictException("At least one active admin must remain.", "last_admin");
            }

            await using var transaction = await _uow.BeginTransactionAsync(cancellationToken);

            target.Role = UserRole.User;
            await _audit.WriteAsync(
                admin.UserId,
                admin.Email,
                "user.demote",
                "User",
                target.UserId.ToString(),
                $"Demoted {target.Email} to User.",
                cancellationToken);

            await _uow.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ProfileMapper.ToAdminUserDto(target);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private async Task<User> LoadActiveAdminAsync(int adminUserId, CancellationToken cancellationToken)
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

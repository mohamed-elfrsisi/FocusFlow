namespace FocusFlow.BLL.Services.Implementations.Administration;

public class AdminModerationService : IAdminModerationService
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditLogWriter _audit;
    private readonly IClock _clock;
    private readonly IAdminUserService _adminUsers;
    private readonly IAdminTeamService _adminTeams;
    private readonly ICommunityNotifier _community;

    public AdminModerationService(
        IUnitOfWork uow,
        IAuditLogWriter audit,
        IClock clock,
        IAdminUserService adminUsers,
        IAdminTeamService adminTeams,
        ICommunityNotifier community)
    {
        _uow = uow;
        _audit = audit;
        _clock = clock;
        _adminUsers = adminUsers;
        _adminTeams = adminTeams;
        _community = community;
    }

    public async Task<AdminReportListDto> GetReportsAsync(
        string? search,
        string? status,
        string? reason,
        string? targetType,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (safePage, safeSize, skip) = AdminHelpers.Paging(page, pageSize);
        var query = _uow.Reports.Query().AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.ReportedUser)
            .Include(r => r.Team)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => r.Reason.Contains(term)
                || (r.Details != null && r.Details.Contains(term))
                || (r.Reporter != null && r.Reporter.FullName.Contains(term))
                || (r.ReportedUser != null && r.ReportedUser.FullName.Contains(term))
                || (r.Team != null && r.Team.TeamName.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReportStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(reason))
        {
            query = query.Where(r => r.Reason == reason);
        }

        if (!string.IsNullOrWhiteSpace(targetType) && Enum.TryParse<ReportTargetType>(targetType, true, out var parsedTarget))
        {
            query = query.Where(r => r.TargetType == parsedTarget);
        }

        var total = await query.CountAsync(cancellationToken);
        var reports = await query.OrderByDescending(r => r.CreatedAt)
            .Skip(skip).Take(safeSize).ToListAsync(cancellationToken);

        var items = reports.Select(r => AdminMapper.ToReportDto(
            r,
            r.Reporter?.FullName ?? "Unknown",
            r.ReportedUser?.FullName,
            r.Team?.TeamName)).ToList();

        return new AdminReportListDto(items, total, safePage, safeSize, AdminHelpers.TotalPages(total, safeSize));
    }

    public async Task<AdminReportDetailDto> GetReportAsync(string adminUserId, int reportId, string? reviewReason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var report = await _uow.Reports.Query().AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.ReportedUser)
            .Include(r => r.Team)
            .FirstOrDefaultAsync(r => r.ReportId == reportId, cancellationToken)
            ?? throw new NotFoundException("Report not found.");

        var context = new List<AdminMessageDto>();
        string? reportedContent = null;
        var note = "Reported content is only available for message reports.";

        if (report.TargetType == ReportTargetType.Message && report.MessageId.HasValue)
        {
            var message = await _uow.TeamMessages.Query().AsNoTracking()
                .Include(m => m.Sender)
                .FirstOrDefaultAsync(m => m.MessageId == report.MessageId.Value, cancellationToken);

            if (message is not null)
            {
                reportedContent = message.Content;
                var surrounding = await _uow.TeamMessages.Query().AsNoTracking()
                    .Include(m => m.Sender)
                    .Where(m => m.TeamId == message.TeamId && m.MessageId >= message.MessageId - 4 && m.MessageId <= message.MessageId + 4)
                    .OrderBy(m => m.MessageId)
                    .ToListAsync(cancellationToken);

                context = surrounding.Select(m => new AdminMessageDto(
                    m.MessageId,
                    m.TeamId,
                    m.SenderId,
                    m.Sender?.FullName ?? "Unknown",
                    m.Content,
                    m.SentAt,
                    m.MessageId == message.MessageId)).ToList();

                await RecordInspectionAsync(admin, report.ReportId, message.MessageId, reviewReason, cancellationToken);
                note = "Only the reported message and a small surrounding context window were accessed. This inspection is audited.";
            }
        }
        else if (report.TargetType == ReportTargetType.ChannelMessage)
        {
            var message = await _uow.ChannelMessages.GetWithDetailsAsync(report.TargetId, cancellationToken);
            if (message is not null)
            {
                reportedContent = message.IsDeleted ? string.Empty : message.Content;
                var surrounding = await _uow.ChannelMessages.Query().AsNoTracking()
                    .Include(m => m.Sender)
                    .Where(m => m.ChannelId == message.ChannelId && m.ThreadId == message.ThreadId &&
                        m.MessageId >= message.MessageId - 4 && m.MessageId <= message.MessageId + 4)
                    .OrderBy(m => m.MessageId)
                    .ToListAsync(cancellationToken);

                context = surrounding.Select(m => new AdminMessageDto(
                    m.MessageId,
                    message.Channel.TeamId,
                    m.SenderId,
                    m.Sender?.FullName ?? "Unknown",
                    m.IsDeleted ? string.Empty : m.Content,
                    m.CreatedAt,
                    m.MessageId == message.MessageId)).ToList();

                await RecordInspectionAsync(admin, report.ReportId, message.MessageId, reviewReason, cancellationToken);
                note = "Only the reported channel message and a small surrounding context window were accessed. This inspection is audited.";
            }
        }
        else if (report.TargetType == ReportTargetType.DirectMessage)
        {
            var message = await _uow.DirectMessages.GetWithDetailsAsync(report.TargetId, cancellationToken);
            if (message is not null)
            {
                reportedContent = message.IsDeleted ? string.Empty : message.Content;
                var surrounding = await _uow.DirectMessages.Query().AsNoTracking()
                    .Include(m => m.Sender)
                    .Where(m => m.ConversationId == message.ConversationId &&
                        m.DirectMessageId >= message.DirectMessageId - 4 && m.DirectMessageId <= message.DirectMessageId + 4)
                    .OrderBy(m => m.DirectMessageId)
                    .ToListAsync(cancellationToken);

                context = surrounding.Select(m => new AdminMessageDto(
                    m.DirectMessageId,
                    0,
                    m.SenderId,
                    m.Sender?.FullName ?? "Unknown",
                    m.IsDeleted ? string.Empty : m.Content,
                    m.SentAt,
                    m.DirectMessageId == message.DirectMessageId)).ToList();

                await RecordInspectionAsync(admin, report.ReportId, message.DirectMessageId, reviewReason, cancellationToken);
                note = "Only the reported direct message and a small surrounding context window were accessed. This inspection is audited.";
            }
        }

        var warnings = new List<AdminUserWarningDto>();
        if (report.ReportedUserId is not null)
        {
            warnings = await LoadWarningsForUserAsync(report.ReportedUserId, cancellationToken);
        }

        var related = await _uow.Reports.Query().AsNoTracking()
            .Include(r => r.Reporter)
            .Include(r => r.ReportedUser)
            .Include(r => r.Team)
            .Where(r => r.ReportId != report.ReportId
                && ((report.MessageId != null && r.MessageId == report.MessageId)
                    || (r.TargetType == report.TargetType && r.TargetId == report.TargetId)
                    || (r.ReportedUserId != null && r.ReportedUserId == report.ReportedUserId)
                    || (r.TeamId != null && r.TeamId == report.TeamId)))
            .OrderByDescending(r => r.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        var team = report.TeamId.HasValue ? await BuildTeamSummaryAsync(report.TeamId.Value, cancellationToken) : null;

        var reportedUser = report.ReportedUserId is null ? null : await _uow.Users.GetByIdAsync(report.ReportedUserId, cancellationToken);
        var bannedIds = await ActiveBanUserIdsAsync(cancellationToken);
        var reportedStatus = reportedUser is null ? null : AdminStatus.Resolve(reportedUser.IsActive, bannedIds.Contains(reportedUser.UserId));

        return new AdminReportDetailDto(
            AdminMapper.ToReportDto(report, report.Reporter?.FullName ?? "Unknown", report.ReportedUser?.FullName, report.Team?.TeamName),
            reportedContent,
            context,
            warnings,
            related.Select(r => AdminMapper.ToReportDto(r, r.Reporter?.FullName ?? "Unknown", r.ReportedUser?.FullName, r.Team?.TeamName)).ToList(),
            team,
            reportedStatus,
            note);
    }

    public async Task<AdminReportDetailDto> TakeActionAsync(string adminUserId, int reportId, ModerationActionRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var report = await _uow.Reports.Query()
            .Include(r => r.ReportedUser)
            .FirstOrDefaultAsync(r => r.ReportId == reportId, cancellationToken)
            ?? throw new NotFoundException("Report not found.");

        var action = (request.Action ?? string.Empty).Trim().ToLowerInvariant();
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);
        var now = _clock.UtcNow;

        switch (action)
        {
            case "underreview":
                report.Status = ReportStatus.UnderReview;
                report.ReviewedByUserId = admin.UserId;
                report.ReviewedAt = now;
                report.AdminDecision = "UnderReview";
                report.AdminReason = reason;
                break;

            case "dismiss":
                report.Status = ReportStatus.Dismissed;
                report.AdminDecision = "Dismissed";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "resolve":
                report.Status = ReportStatus.Resolved;
                report.AdminDecision = "Resolved";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "escalate":
                report.Status = ReportStatus.Escalated;
                report.AdminDecision = "Escalated";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "deletemessage":
                if (report.TargetType == ReportTargetType.Message && report.MessageId.HasValue)
                {
                    var teamMessage = await _uow.TeamMessages.GetByIdAsync(report.MessageId.Value, cancellationToken)
                        ?? throw new NotFoundException("The reported message no longer exists.");
                    _uow.TeamMessages.Remove(teamMessage);
                }
                else if (report.TargetType == ReportTargetType.ChannelMessage)
                {
                    var channelMessage = await _uow.ChannelMessages.GetWithDetailsAsync(report.TargetId, cancellationToken)
                        ?? throw new NotFoundException("The reported message no longer exists.");
                    if (!channelMessage.IsDeleted)
                    {
                        channelMessage.IsDeleted = true;
                        channelMessage.Content = string.Empty;
                        var dto = CommunityMapper.ToDto(channelMessage);
                        await _community.NotifyMessageDeletedAsync(channelMessage.Channel.TeamId,
                            new MessageDeletedDto(channelMessage.ChannelId, channelMessage.ThreadId, channelMessage.MessageId), cancellationToken);
                        await _community.NotifyMessageUpdatedAsync(channelMessage.Channel.TeamId, dto, cancellationToken);
                    }
                }
                else if (report.TargetType == ReportTargetType.DirectMessage)
                {
                    var directMessage = await _uow.DirectMessages.GetWithDetailsAsync(report.TargetId, cancellationToken)
                        ?? throw new NotFoundException("The reported message no longer exists.");
                    if (!directMessage.IsDeleted)
                    {
                        directMessage.IsDeleted = true;
                        directMessage.Content = string.Empty;
                        var peerId = directMessage.Conversation.UserLowId == directMessage.SenderId
                            ? directMessage.Conversation.UserHighId
                            : directMessage.Conversation.UserLowId;
                        var dto = CommunityMapper.ToDto(directMessage, peerId);
                        await _community.NotifyDirectMessageUpdatedAsync(peerId, dto, cancellationToken);
                    }
                }
                else
                {
                    throw new ValidationException("This report has no message to delete.");
                }

                report.Status = ReportStatus.Resolved;
                report.AdminDecision = "MessageDeleted";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "warn":
            case "strike":
                await RequireReportedUserAsync(report);
                await IssueWarningCoreAsync(admin, report, request.ViolationType, reason, action == "strike", cancellationToken);
                report.Status = ReportStatus.Resolved;
                report.AdminDecision = action == "strike" ? "StrikeIssued" : "WarningIssued";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "suspend":
                await RequireReportedUserAsync(report);
                await _adminUsers.SuspendAsync(admin.UserId, report.ReportedUserId!, new AdminSuspendRequest(reason, 7), cancellationToken);
                report.Status = ReportStatus.Resolved;
                report.AdminDecision = "AccountSuspended";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "ban":
                await RequireReportedUserAsync(report);
                await _adminUsers.BanAsync(admin.UserId, report.ReportedUserId!, new AdminBanRequest(reason), cancellationToken);
                report.Status = ReportStatus.Resolved;
                report.AdminDecision = "AccountBanned";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "lockteam":
                if (!report.TeamId.HasValue)
                {
                    throw new ValidationException("This report is not linked to a team.");
                }

                await _adminTeams.LockAsync(admin.UserId, report.TeamId.Value, reason, cancellationToken);
                report.Status = ReportStatus.Resolved;
                report.AdminDecision = "TeamLocked";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            case "deleteteam":
                if (!report.TeamId.HasValue)
                {
                    throw new ValidationException("This report is not linked to a team.");
                }

                await _adminTeams.DeleteTeamAsync(admin.UserId, report.TeamId.Value, reason, cancellationToken);
                report.TeamId = null;
                report.Status = ReportStatus.Resolved;
                report.AdminDecision = "TeamDeleted";
                report.AdminReason = reason;
                MarkResolved(report, admin.UserId, now);
                break;

            default:
                throw new ValidationException("Unknown moderation action.");
        }

        report.ReviewedByUserId ??= admin.UserId;
        report.ReviewedAt ??= now;
        _uow.Reports.Update(report);

        await _audit.WriteAsync(admin.UserId, admin.Email, "moderation.report.review", "Report", report.ReportId.ToString(),
            $"Action {action} on report #{report.ReportId}. Reason: {reason}", cancellationToken);

        await _uow.SaveChangesAsync(cancellationToken);
        return await GetReportAsync(admin.UserId, reportId, "Post-action verification", cancellationToken);
    }

    public async Task<AdminModerationQueueDto> GetQueueAsync(CancellationToken cancellationToken = default)
    {
        var reports = await _uow.Reports.Query().AsNoTracking()
            .Include(r => r.Reporter).Include(r => r.ReportedUser).Include(r => r.Team)
            .Where(r => r.Status == ReportStatus.Pending || r.Status == ReportStatus.Open || r.Status == ReportStatus.UnderReview)
            .OrderByDescending(r => r.CreatedAt)
            .Take(15)
            .ToListAsync(cancellationToken);

        var warnings = await LoadWarningsAsync(null, cancellationToken);
        var restrictions = await LoadRestrictionsAsync(null, cancellationToken);
        var appeals = await LoadAppealsAsync(null, cancellationToken);

        return new AdminModerationQueueDto(
            reports.Select(r => AdminMapper.ToReportDto(r, r.Reporter?.FullName ?? "Unknown", r.ReportedUser?.FullName, r.Team?.TeamName)).ToList(),
            warnings.Take(15).ToList(),
            restrictions.Take(15).ToList(),
            appeals.Take(15).ToList());
    }

    public Task<IReadOnlyList<AdminWarningDto>> GetWarningsAsync(string? search, CancellationToken cancellationToken = default)
        => LoadWarningsAsync(search, cancellationToken);

    public Task<IReadOnlyList<AdminRestrictionDto>> GetRestrictionsAsync(string? search, CancellationToken cancellationToken = default)
        => LoadRestrictionsAsync(search, cancellationToken);

    public Task<IReadOnlyList<AdminAppealDto>> GetAppealsAsync(string? status, CancellationToken cancellationToken = default)
        => LoadAppealsAsync(status, cancellationToken);

    public async Task<AdminWarningDto> CancelWarningAsync(string adminUserId, int warningId, string reason, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var text = InputValidator.RequiredText(reason, "Reason", 3, 2000);
        var warning = await _uow.UserWarnings.GetByIdAsync(warningId, cancellationToken)
            ?? throw new NotFoundException("Warning not found.");

        var user = await _uow.Users.GetByIdAsync(warning.UserId, cancellationToken);
        warning.Status = WarningStatus.Cancelled;
        warning.CancellationReason = text;
        warning.CancelledAt = _clock.UtcNow;
        _uow.UserWarnings.Update(warning);
        await _uow.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(admin.UserId, admin.Email, "moderation.warning.cancel", "UserWarning", warning.UserWarningId.ToString(),
            $"Cancelled warning #{warning.WarningNumber} for {user?.Email ?? warning.UserId}. Reason: {text}", cancellationToken);

        return AdminMapper.ToWarningDto(warning, user?.FullName ?? "Unknown", user?.Email ?? string.Empty, admin.Email);
    }

    public async Task<AdminAppealDto> DecideAppealAsync(string adminUserId, int appealId, AdminAppealDecisionRequest request, CancellationToken cancellationToken = default)
    {
        var admin = await LoadActiveAdminAsync(adminUserId, cancellationToken);
        var decision = (request.Decision ?? string.Empty).Trim();
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);
        if (!decision.Equals("Approved", StringComparison.OrdinalIgnoreCase)
            && !decision.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Decision must be Approved or Rejected.");
        }

        var appeal = await _uow.ModerationAppeals.Query()
            .Include(a => a.Warning)
            .Include(a => a.Restriction)
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.ModerationAppealId == appealId, cancellationToken)
            ?? throw new NotFoundException("Appeal not found.");

        if (appeal.Status is AppealStatus.Approved or AppealStatus.Rejected)
        {
            throw new ConflictException("This appeal has already been decided.", "appeal_decided");
        }

        var now = _clock.UtcNow;
        var approved = decision.Equals("Approved", StringComparison.OrdinalIgnoreCase);
        appeal.Status = approved ? AppealStatus.Approved : AppealStatus.Rejected;
        appeal.ReviewedByUserId = admin.UserId;
        appeal.ReviewedAt = now;
        appeal.DecisionReason = reason;

        if (approved)
        {
            if (appeal.Warning is not null)
            {
                appeal.Warning.Status = WarningStatus.Reversed;
                _uow.UserWarnings.Update(appeal.Warning);
            }

            if (appeal.Restriction is not null)
            {
                appeal.Restriction.IsActive = false;
                appeal.Restriction.RevokedAt = now;
                appeal.Restriction.RevokedByUserId = admin.UserId;
                _uow.UserRestrictions.Update(appeal.Restriction);

                if (appeal.Restriction.Type == RestrictionType.Ban && appeal.User is not null)
                {
                    appeal.User.IsActive = true;
                    _uow.Users.Update(appeal.User);
                }
            }
        }

        _uow.ModerationAppeals.Update(appeal);
        await _uow.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(admin.UserId, admin.Email, "moderation.appeal.decide", "ModerationAppeal", appeal.ModerationAppealId.ToString(),
            $"Appeal #{appeal.ModerationAppealId} {appeal.Status}. Reason: {reason}", cancellationToken);

        return AdminMapperToAppeal(appeal, appeal.User?.FullName ?? "Unknown", appeal.User?.Email ?? string.Empty, admin.FullName);
    }

    public async Task<Report> SubmitReportAsync(string reporterUserId, SubmitReportRequest request, CancellationToken cancellationToken = default)
    {
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 2, 200);
        var targetType = Enum.TryParse<ReportTargetType>(request.TargetType, true, out var parsed)
            && parsed is ReportTargetType.Message or ReportTargetType.Team or ReportTargetType.ChannelMessage or ReportTargetType.DirectMessage
            ? parsed
            : throw new ValidationException("Target type must be Message, ChannelMessage, DirectMessage or Team.");

        var reporter = await _uow.Users.GetByIdAsync(reporterUserId, cancellationToken)
            ?? throw new ForbiddenException("You must be signed in to report.");

        string? reportedUserId = null;
        int? teamId = null;
        int? messageId = null;

        if (targetType == ReportTargetType.Message)
        {
            var message = await _uow.TeamMessages.GetByIdAsync(request.TargetId, cancellationToken)
                ?? throw new NotFoundException("Message not found.");
            var isMember = await _uow.TeamMembers.AnyAsync(
                m => m.TeamId == message.TeamId && m.UserId == reporterUserId, cancellationToken);
            if (!isMember)
            {
                throw new ForbiddenException("You can only report messages in teams you belong to.");
            }

            if (message.SenderId == reporterUserId)
            {
                throw new ConflictException("You cannot report your own message.", "self_report");
            }

            teamId = message.TeamId;
            messageId = message.MessageId;
            reportedUserId = message.SenderId;
        }
        else if (targetType == ReportTargetType.ChannelMessage)
        {
            var message = await _uow.ChannelMessages.GetWithDetailsAsync(request.TargetId, cancellationToken)
                ?? throw new NotFoundException("Message not found.");
            var isMember = await _uow.TeamMembers.AnyAsync(
                m => m.TeamId == message.Channel.TeamId && m.UserId == reporterUserId, cancellationToken);
            if (!isMember)
            {
                throw new ForbiddenException("You can only report messages in teams you belong to.");
            }

            if (message.SenderId == reporterUserId)
            {
                throw new ConflictException("You cannot report your own message.", "self_report");
            }

            teamId = message.Channel.TeamId;
            reportedUserId = message.SenderId;
        }
        else if (targetType == ReportTargetType.DirectMessage)
        {
            var message = await _uow.DirectMessages.GetWithDetailsAsync(request.TargetId, cancellationToken)
                ?? throw new NotFoundException("Message not found.");
            var conversation = message.Conversation;
            var isParticipant = conversation.UserLowId == reporterUserId || conversation.UserHighId == reporterUserId;
            if (!isParticipant)
            {
                throw new ForbiddenException("You can only report messages from your own conversations.");
            }

            if (message.SenderId == reporterUserId)
            {
                throw new ConflictException("You cannot report your own message.", "self_report");
            }

            reportedUserId = message.SenderId;
        }
        else
        {
            teamId = request.TargetId;
            var isMember = await _uow.TeamMembers.AnyAsync(
                m => m.TeamId == teamId && m.UserId == reporterUserId, cancellationToken);
            if (!isMember)
            {
                throw new ForbiddenException("You can only report teams you belong to.");
            }
        }

        var report = new Report
        {
            ReporterId = reporterUserId,
            ReportedUserId = reportedUserId,
            MessageId = messageId,
            TeamId = teamId,
            TargetType = targetType,
            TargetId = request.TargetId,
            Reason = reason,
            Details = string.IsNullOrWhiteSpace(request.Details) ? null : request.Details.Trim(),
            Status = ReportStatus.Pending,
            CreatedAt = _clock.UtcNow
        };

        await _uow.Reports.AddAsync(report, cancellationToken);

        var admins = await _uow.Users.Query().AsNoTracking()
            .Where(u => u.Role == UserRole.Admin && u.IsActive)
            .Select(u => u.UserId)
            .ToListAsync(cancellationToken);
        foreach (var adminId in admins)
        {
            await _uow.Notifications.AddAsync(new Notification
            {
                UserId = adminId,
                NotifType = NotificationType.Announcement,
                Message = $"New {targetType.ToString().ToLowerInvariant()} report from {reporter.FullName}: {reason}.",
                IsRead = false,
                IsEmailed = false,
                CreatedAt = _clock.UtcNow
            }, cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return report;
    }

    public async Task<ModerationAppeal> SubmitAppealAsync(string userId, SubmitAppealRequest request, CancellationToken cancellationToken = default)
    {
        var reason = InputValidator.RequiredText(request.Reason, "Reason", 3, 2000);
        if (request.WarningId is null && request.RestrictionId is null)
        {
            throw new ValidationException("An appeal must reference a warning or a restriction.");
        }

        if (request.WarningId is not null)
        {
            var warning = await _uow.UserWarnings.GetByIdAsync(request.WarningId.Value, cancellationToken)
                ?? throw new NotFoundException("Warning not found.");
            if (warning.UserId != userId)
            {
                throw new ForbiddenException("You can only appeal your own warnings.");
            }
        }

        if (request.RestrictionId is not null)
        {
            var restriction = await _uow.UserRestrictions.GetByIdAsync(request.RestrictionId.Value, cancellationToken)
                ?? throw new NotFoundException("Restriction not found.");
            if (restriction.UserId != userId)
            {
                throw new ForbiddenException("You can only appeal your own restrictions.");
            }
        }

        var existing = await _uow.ModerationAppeals.AnyAsync(
            a => a.UserId == userId
                && ((request.WarningId != null && a.UserWarningId == request.WarningId)
                    || (request.RestrictionId != null && a.UserRestrictionId == request.RestrictionId))
                && (a.Status == AppealStatus.Pending || a.Status == AppealStatus.UnderReview),
            cancellationToken);
        if (existing)
        {
            throw new ConflictException("You already have an open appeal for this decision.", "appeal_exists");
        }

        var appeal = new ModerationAppeal
        {
            UserId = userId,
            UserWarningId = request.WarningId,
            UserRestrictionId = request.RestrictionId,
            Reason = reason,
            Status = AppealStatus.Pending,
            CreatedAt = _clock.UtcNow
        };
        await _uow.ModerationAppeals.AddAsync(appeal, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        return appeal;
    }

    private async Task IssueWarningCoreAsync(User admin, Report report, string? violationType, string reason, bool isStrike, CancellationToken cancellationToken)
    {
        var userId = report.ReportedUserId!;
        var activeWarnings = await _uow.UserWarnings.Query().AsNoTracking()
            .Where(w => w.UserId == userId && w.Status == WarningStatus.Active)
            .Select(w => new { w.IsStrike })
            .ToListAsync(cancellationToken);

        var warningNumber = EnforcementPolicy.NextWarningNumber(activeWarnings.Count);
        var activeStrikes = activeWarnings.Count(w => w.IsStrike);

        var moderationCase = new ModerationCase
        {
            UserId = userId,
            TeamId = report.TeamId,
            ReportId = report.ReportId,
            Status = ModerationCaseStatus.Resolved,
            Summary = $"Violation confirmed from report #{report.ReportId}: {reason}",
            OpenedAt = _clock.UtcNow,
            ClosedAt = _clock.UtcNow
        };
        await _uow.ModerationCases.AddAsync(moderationCase, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        var warning = new UserWarning
        {
            UserId = userId,
            ModerationCaseId = moderationCase.ModerationCaseId,
            WarningNumber = warningNumber,
            ViolationType = ParseViolation(violationType, report.Reason),
            IsStrike = isStrike,
            Reason = reason,
            EvidenceReference = report.TargetType == ReportTargetType.Team ? $"Report #{report.ReportId}" : $"Message #{report.TargetId}",
            IssuedByUserId = admin.UserId,
            IssuedAt = _clock.UtcNow,
            Status = WarningStatus.Active
        };
        await _uow.UserWarnings.AddAsync(warning, cancellationToken);

        await _uow.Notifications.AddAsync(new Notification
        {
            UserId = userId,
            NotifType = NotificationType.Announcement,
            Message = $"You received {(isStrike ? "a strike" : $"warning {warningNumber}")}. Reason: {reason}",
            IsRead = false,
            IsEmailed = false,
            CreatedAt = _clock.UtcNow
        }, cancellationToken);

        await _uow.SaveChangesAsync(cancellationToken);

        await _audit.WriteAsync(admin.UserId, admin.Email, isStrike ? "moderation.strike.issue" : "moderation.warning.issue",
            "UserWarning", warning.UserWarningId.ToString(),
            $"Issued {(isStrike ? "strike" : "warning")} #{warningNumber} to {userId}. Reason: {reason}", cancellationToken);

        if (EnforcementPolicy.ShouldBan(warningNumber, isStrike, activeStrikes + (isStrike ? 1 : 0)))
        {
            await _adminUsers.BanAsync(admin.UserId, userId,
                new AdminBanRequest($"Automatic enforcement after warning #{warningNumber}. {reason}"), cancellationToken);
        }
    }

    private async Task RecordInspectionAsync(User admin, int reportId, int messageId, string? reviewReason, CancellationToken cancellationToken)
    {
        await _uow.MessageInspections.AddAsync(new MessageInspection
        {
            AdminUserId = admin.UserId,
            ReportId = reportId,
            MessageId = messageId,
            ReviewReason = string.IsNullOrWhiteSpace(reviewReason)
                ? "Authorized review of reported message"
                : reviewReason.Trim(),
            AccessedAt = _clock.UtcNow
        }, cancellationToken);

        await _audit.WriteAsync(admin.UserId, admin.Email, "moderation.message.inspect", "Report", reportId.ToString(),
            $"Inspected message #{messageId} for report #{reportId}.", cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<AdminUserWarningDto>> LoadWarningsForUserAsync(string userId, CancellationToken cancellationToken)
    {
        var warnings = await _uow.UserWarnings.Query().AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.IssuedAt)
            .ToListAsync(cancellationToken);

        var issuerIds = warnings.Select(w => w.IssuedByUserId).Distinct().ToList();
        var issuers = await _uow.Users.Query().AsNoTracking()
            .Where(u => issuerIds.Contains(u.UserId))
            .Select(u => new { u.UserId, u.FullName })
            .ToDictionaryAsync(u => u.UserId, u => u.FullName, cancellationToken);

        return warnings.Select(w => AdminMapper.ToUserWarningDto(
            w, issuers.GetValueOrDefault(w.IssuedByUserId) ?? "System")).ToList();
    }

    private async Task<IReadOnlyList<AdminWarningDto>> LoadWarningsAsync(string? search, CancellationToken cancellationToken)
    {
        var query = _uow.UserWarnings.Query().AsNoTracking().Include(w => w.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(w => w.Reason.Contains(term)
                || (w.User != null && (w.User.FullName.Contains(term) || w.User.Email.Contains(term))));
        }

        var warnings = await query.OrderByDescending(w => w.IssuedAt).Take(200).ToListAsync(cancellationToken);
        var issuerIds = warnings.Select(w => w.IssuedByUserId).Distinct().ToList();
        var issuers = await _uow.Users.Query().AsNoTracking()
            .Where(u => issuerIds.Contains(u.UserId))
            .Select(u => new { u.UserId, u.FullName })
            .ToDictionaryAsync(u => u.UserId, u => u.FullName, cancellationToken);

        return warnings.Select(w => AdminMapper.ToWarningDto(
            w, w.User?.FullName ?? "Unknown", w.User?.Email ?? string.Empty,
            issuers.GetValueOrDefault(w.IssuedByUserId) ?? "System")).ToList();
    }

    private async Task<IReadOnlyList<AdminRestrictionDto>> LoadRestrictionsAsync(string? search, CancellationToken cancellationToken)
    {
        var query = _uow.UserRestrictions.Query().AsNoTracking().Include(r => r.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => r.Reason.Contains(term)
                || (r.User != null && (r.User.FullName.Contains(term) || r.User.Email.Contains(term))));
        }

        var restrictions = await query.OrderByDescending(r => r.IssuedAt).Take(200).ToListAsync(cancellationToken);
        var issuerIds = restrictions.Select(r => r.IssuedByUserId).Distinct().ToList();
        var issuers = await _uow.Users.Query().AsNoTracking()
            .Where(u => issuerIds.Contains(u.UserId))
            .Select(u => new { u.UserId, u.FullName })
            .ToDictionaryAsync(u => u.UserId, u => u.FullName, cancellationToken);

        return restrictions.Select(r => new AdminRestrictionDto(
            r.UserRestrictionId,
            r.UserId,
            r.User?.FullName ?? "Unknown",
            r.User?.Email ?? string.Empty,
            r.Type.ToString(),
            r.Reason,
            r.ReportId?.ToString(),
            issuers.GetValueOrDefault(r.IssuedByUserId) ?? "System",
            r.IssuedAt,
            r.ExpiresAt,
            r.IsActive)).ToList();
    }

    private async Task<IReadOnlyList<AdminAppealDto>> LoadAppealsAsync(string? status, CancellationToken cancellationToken)
    {
        var query = _uow.ModerationAppeals.Query().AsNoTracking()
            .Include(a => a.User)
            .Include(a => a.Warning)
            .Include(a => a.Restriction)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<AppealStatus>(status, true, out var parsed))
        {
            query = query.Where(a => a.Status == parsed);
        }

        var appeals = await query.OrderByDescending(a => a.CreatedAt).Take(200).ToListAsync(cancellationToken);
        var reviewerIds = appeals.Where(a => a.ReviewedByUserId != null)
            .Select(a => a.ReviewedByUserId!).Distinct().ToList();
        var reviewers = await _uow.Users.Query().AsNoTracking()
            .Where(u => reviewerIds.Contains(u.UserId))
            .Select(u => new { u.UserId, u.FullName })
            .ToDictionaryAsync(u => u.UserId, u => u.FullName, cancellationToken);

        return appeals.Select(a => AdminMapperToAppeal(
            a, a.User?.FullName ?? "Unknown", a.User?.Email ?? string.Empty,
            a.ReviewedByUserId is null ? null : reviewers.GetValueOrDefault(a.ReviewedByUserId))).ToList();
    }

    private static AdminAppealDto AdminMapperToAppeal(ModerationAppeal appeal, string userName, string userEmail, string? reviewer)
    {
        var target = appeal.UserWarningId is not null
            ? $"Warning #{appeal.UserWarningId}"
            : $"Restriction #{appeal.UserRestrictionId}";
        return new AdminAppealDto(
            appeal.ModerationAppealId,
            appeal.UserId,
            userName,
            userEmail,
            target,
            appeal.Reason,
            appeal.Status.ToString(),
            appeal.CreatedAt,
            reviewer,
            appeal.ReviewedAt,
            appeal.DecisionReason);
    }

    private async Task<AdminTeamListItemDto?> BuildTeamSummaryAsync(int teamId, CancellationToken cancellationToken)
    {
        var team = await _uow.Teams.Query().AsNoTracking().Include(t => t.Owner)
            .FirstOrDefaultAsync(t => t.TeamId == teamId, cancellationToken);
        if (team is null)
        {
            return null;
        }

        var memberCount = await _uow.TeamMembers.CountAsync(m => m.TeamId == teamId, cancellationToken);
        var messageCount = await _uow.TeamMessages.CountAsync(m => m.TeamId == teamId, cancellationToken);
        var completedTasks = await _uow.TeamTasks.CountAsync(t => t.TeamId == teamId && t.IsDone, cancellationToken);
        var reportCount = await _uow.Reports.CountAsync(r => r.TeamId == teamId, cancellationToken);
        var status = team.IsOwnerless ? "Ownerless" : team.IsLocked ? "Locked" : "Active";

        return new AdminTeamListItemDto(
            team.TeamId, team.TeamName, team.Owner.FullName, team.Owner.Email,
            memberCount, team.CreatedAt, messageCount, 0, completedTasks, reportCount, status);
    }

    private async Task RequireReportedUserAsync(Report report)
    {
        if (report.ReportedUserId is null)
        {
            throw new ValidationException("This report is not linked to a user account.");
        }

        await Task.CompletedTask;
    }

    public async Task<IReadOnlyList<AdminUserWarningDto>> GetMyWarningsAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _uow.UserWarnings.Query().AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.IssuedAt)
            .Select(w => new AdminUserWarningDto(
                w.UserWarningId,
                w.WarningNumber,
                w.ViolationType.ToString(),
                w.IsStrike,
                w.Reason,
                w.Status.ToString(),
                w.IssuedByUserId,
                w.IssuedAt,
                w.EvidenceReference))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AdminAppealDto>> GetMyAppealsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var appeals = await _uow.ModerationAppeals.Query().AsNoTracking()
            .Include(a => a.User)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        return appeals.Select(a => new AdminAppealDto(
            a.ModerationAppealId,
            a.UserId,
            a.User?.FullName ?? "Unknown",
            a.User?.Email ?? string.Empty,
            a.UserWarningId.HasValue ? $"Warning #{a.UserWarningId}" : a.UserRestrictionId.HasValue ? $"Restriction #{a.UserRestrictionId}" : "Account",
            a.Reason,
            a.Status.ToString(),
            a.CreatedAt,
            a.ReviewedByUserId,
            a.ReviewedAt,
            a.DecisionReason)).ToList();
    }

    private static void MarkResolved(Report report, string adminUserId, DateTime now)
    {
        report.ResolvedByUserId = adminUserId;
        report.ResolvedAt = now;
        report.ResolutionNote ??= report.AdminReason;
    }

    private static ViolationType ParseViolation(string? value, string fallbackReason)
    {
        if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse<ViolationType>(value, true, out var parsed))
        {
            return parsed;
        }

        var normalized = (fallbackReason ?? string.Empty).Replace(" ", string.Empty);
        return Enum.TryParse<ViolationType>(normalized, true, out var fromReason) ? fromReason : ViolationType.Other;
    }

    private async Task<List<string>> ActiveBanUserIdsAsync(CancellationToken cancellationToken)
        => await _uow.UserRestrictions.Query().AsNoTracking()
            .Where(r => r.IsActive && r.Type == RestrictionType.Ban)
            .Select(r => r.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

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

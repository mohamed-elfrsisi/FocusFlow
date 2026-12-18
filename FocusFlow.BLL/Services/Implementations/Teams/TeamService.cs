using FocusFlow.BLL.Localization;

namespace FocusFlow.BLL.Services.Implementations.Teams;

public class TeamService : ITeamService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ITokenService _tokens;
    private readonly INotificationService _notifications;
    private readonly IRealtimeNotifier _notifier;
    private readonly AppOptions _options;

    public TeamService(
        IUnitOfWork uow,
        IClock clock,
        ITokenService tokens,
        INotificationService notifications,
        IRealtimeNotifier notifier,
        IOptions<AppOptions> options)
    {
        _uow = uow;
        _clock = clock;
        _tokens = tokens;
        _notifications = notifications;
        _notifier = notifier;
        _options = options.Value;
    }

    public async Task<IReadOnlyList<TeamSummaryDto>> GetTeamsAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var memberships = await _uow.Teams.GetMembershipsForUserAsync(userId, cancellationToken);
            var teamIds = memberships.Select(m => m.TeamId).ToList();
            var memberCounts = await _uow.TeamMembers.Query()
                .Where(m => teamIds.Contains(m.TeamId))
                .GroupBy(m => m.TeamId)
                .Select(g => new { TeamId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TeamId, x => x.Count, cancellationToken);
            var activeSessions = await _uow.Sessions.GetActiveForTeamsAsync(teamIds, cancellationToken);
            var activeByTeam = activeSessions
                .Where(s => s.TeamId.HasValue)
                .GroupBy(s => s.TeamId!.Value)
                .ToDictionary(g => g.Key, g => g.First());

            return memberships.Select(m =>
            {
                var active = activeByTeam.GetValueOrDefault(m.TeamId);
                return new TeamSummaryDto(
                    m.TeamId,
                    m.Team.TeamName,
                    m.Role.ToString(),
                    active is not null,
                    active?.SessionId,
                    memberCounts.GetValueOrDefault(m.TeamId));
            }).ToList();
        }
        catch (AppException)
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

    /// <summary>
    /// Creates a new team and makes the user its owner.
    /// </summary>
    public async Task<TeamRoomDto> CreateTeamAsync(string userId, CreateTeamRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var name = InputValidator.RequiredText(request.TeamName, "Team name", 3, 80);
            var studyMode = InputValidator.StudyMode(request.StudyMode);
            if (await _uow.Teams.IsNameTakenAsync(name, cancellationToken))
            {
                throw new ConflictException("A team with this name already exists.", "team_name_taken");
            }

            var team = new Team
            {
                TeamName = name,
                OwnerId = userId,
                StudyMode = studyMode,
                JoinToken = _tokens.CreateSecureToken(),
                AccessMode = AccessMode.Closed,
                CreatedAt = _clock.UtcNow
            };

            await _uow.ExecuteInTransactionAsync(async ct =>
            {
                await _uow.Teams.AddAsync(team, ct);
                await _uow.SaveChangesAsync(ct);

                await _uow.TeamMembers.AddAsync(new TeamMember
                {
                    TeamId = team.TeamId,
                    UserId = userId,
                    Role = TeamRole.Owner,
                    JoinedAt = _clock.UtcNow,
                    TotalCompleted = 0
                }, ct);
                await _uow.SaveChangesAsync(ct);
            }, cancellationToken);

            return await GetTeamRoomAsync(userId, team.TeamId, cancellationToken);
        }
        catch (AppException)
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

    public async Task<IReadOnlyList<TeamSearchResultDto>> SearchTeamsAsync(string name, CancellationToken cancellationToken = default)
    {
        try
        {
            var term = InputValidator.RequiredText(name, "Team name", 1, 80);
            return await _uow.Teams.Query().AsNoTracking()
                .Where(t => t.TeamName.Contains(term))
                .OrderBy(t => t.TeamName)
                .Take(20)
                .Select(t => new TeamSearchResultDto(t.TeamId, t.TeamName, t.Members.Count))
                .ToListAsync(cancellationToken);
        }
        catch (AppException)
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

    /// <summary>
    /// Creates a join request and notifies the team owner.
    /// </summary>
    public async Task<MessageResponse> RequestJoinAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await _uow.Teams.GetWithOwnerAsync(teamId, cancellationToken)
                ?? throw new NotFoundException("Team not found.");
            var membership = await _uow.Teams.GetMembershipAsync(teamId, userId, cancellationToken);
            if (membership is not null)
            {
                throw new ConflictException("You are already a member of this team.", "already_member");
            }

            var pending = await _uow.Teams.GetPendingInvitationAsync(teamId, userId, cancellationToken);
            if (pending is not null)
            {
                throw new ConflictException("You already have a pending request for this team.", "request_pending");
            }

            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            var invitation = new TeamInvitation
            {
                TeamId = teamId,
                UserId = userId,
                Source = InvitationSource.Search,
                Status = InvitationStatus.Pending,
                RequestedAt = _clock.UtcNow
            };
            await _uow.TeamInvitations.AddAsync(invitation, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            await _notifications.NotifyJoinRequestAsync(team.OwnerId, teamId, team.TeamName, user.FullName, cancellationToken);
            await _notifier.NotifyJoinRequestAsync(team.OwnerId, new TeamInvitationDto(
                invitation.InvitationId, teamId, userId, user.FullName, user.Email, invitation.Source.ToString(), invitation.RequestedAt), cancellationToken);

            return new MessageResponse(CultureText.T("Join request sent. The team owner will review it.", "تم إرسال طلب الانضمام. سيراجعه مالك الفريق."));
        }
        catch (AppException)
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

    public async Task<InvitePreviewDto> PreviewInviteAsync(string joinToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await _uow.Teams.GetByJoinTokenAsync(joinToken, cancellationToken)
                ?? throw new NotFoundException("This invite link is invalid.");
            return new InvitePreviewDto(team.TeamId, team.TeamName, team.AccessMode.ToString());
        }
        catch (AppException)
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

    /// <summary>
    /// Adds the user to a team using an invite token.
    /// </summary>
    public async Task<JoinResultDto> JoinByInviteAsync(string userId, string joinToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await _uow.Teams.GetByJoinTokenAsync(joinToken, cancellationToken)
                ?? throw new NotFoundException("This invite link is invalid.");

            var membership = await _uow.Teams.GetMembershipAsync(team.TeamId, userId, cancellationToken);
            if (membership is not null)
            {
                return new JoinResultDto("joined", team.TeamId);
            }

            if (team.AccessMode == AccessMode.Closed)
            {
                var pending = await _uow.Teams.GetPendingInvitationAsync(team.TeamId, userId, cancellationToken);
                if (pending is null)
                {
                    var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                        ?? throw new NotFoundException("User not found.");
                    var invitation = new TeamInvitation
                    {
                        TeamId = team.TeamId,
                        UserId = userId,
                        Source = InvitationSource.Link,
                        Status = InvitationStatus.Pending,
                        RequestedAt = _clock.UtcNow
                    };
                    await _uow.TeamInvitations.AddAsync(invitation, cancellationToken);
                    await _uow.SaveChangesAsync(cancellationToken);
                    await _notifications.NotifyJoinRequestAsync(team.OwnerId, team.TeamId, team.TeamName, user.FullName, cancellationToken);
                    await _notifier.NotifyJoinRequestAsync(team.OwnerId, new TeamInvitationDto(
                        invitation.InvitationId, team.TeamId, userId, user.FullName, user.Email, invitation.Source.ToString(), invitation.RequestedAt), cancellationToken);
                }

                return new JoinResultDto("pending", team.TeamId);
            }

            var member = await _uow.ExecuteInTransactionAsync(async ct =>
            {
                var created = new TeamMember
                {
                    TeamId = team.TeamId,
                    UserId = userId,
                    Role = TeamRole.Member,
                    JoinedAt = _clock.UtcNow,
                    TotalCompleted = 0
                };
                await _uow.TeamMembers.AddAsync(created, ct);

                var pendingInvitation = await _uow.Teams.GetPendingInvitationAsync(team.TeamId, userId, ct);
                if (pendingInvitation is not null)
                {
                    pendingInvitation.Status = InvitationStatus.Accepted;
                    pendingInvitation.RespondedAt = _clock.UtcNow;
                }

                await _uow.SaveChangesAsync(ct);
                return created;
            }, cancellationToken);

            var rank = await GetMemberRankAsync(team.TeamId, userId, cancellationToken);
            var joinedUser = await _uow.Users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User not found.");
            await _notifier.NotifyMemberJoinedAsync(team.TeamId, new TeamMemberDto(
                userId, joinedUser.FullName, ApiUrls.Avatar(userId, joinedUser.ProfileImage), "Member", member.JoinedAt, 0, rank), cancellationToken);
            await _notifier.NotifyLeaderboardAsync(team.TeamId, await GetLeaderboardCoreAsync(team.TeamId, cancellationToken), cancellationToken);

            return new JoinResultDto("joined", team.TeamId);
        }
        catch (AppException)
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

    /// <summary>
    /// Builds the full team room view: members, active session, invites and leaderboard.
    /// </summary>
    public async Task<TeamRoomDto> GetTeamRoomAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await _uow.Teams.GetWithMembersAsync(teamId, cancellationToken)
                ?? throw new NotFoundException("Team not found.");
            var membership = team.Members.FirstOrDefault(m => m.UserId == userId)
                ?? throw new ForbiddenException("Only team members can open this team.");

            var ranked = RankingCalculator.Rank(
                team.Members.OrderByDescending(m => m.TotalCompleted).ThenBy(m => m.JoinedAt).ThenBy(m => m.TeamMemberId),
                m => m.TotalCompleted);

            var members = ranked.Select(r => TeamMapper.ToMemberDto(r.Item, r.Rank)).ToList();

            var lastSession = await _uow.Sessions.GetLastClosedTeamSessionAsync(teamId, cancellationToken);
            LastSessionWinnerDto? winner = null;
            if (lastSession is not null && lastSession.Participants.Count > 0)
            {
                var max = lastSession.Participants.Max(p => p.TasksCompleted);
                var top = lastSession.Participants
                    .Where(p => p.TasksCompleted == max)
                    .OrderBy(p => p.JoinedAt)
                    .First();
                winner = new LastSessionWinnerDto(top.UserId, top.User.FullName, top.TasksCompleted);
            }

            var active = await _uow.Sessions.GetActiveForTeamAsync(teamId, cancellationToken);
            ActiveSessionSummaryDto? activeDto = null;
            if (active is not null)
            {
                activeDto = new ActiveSessionSummaryDto(
                    active.SessionId,
                    active.TimerMode.ToString(),
                    active.StartedByUser.FullName,
                    active.StartedAt);
            }

            var isOwner = team.OwnerId == userId;
            var pendingCount = isOwner
                ? (await _uow.Teams.GetPendingInvitationsAsync(teamId, cancellationToken)).Count
                : (int?)null;
            var inviteLink = isOwner
                ? $"{_options.BaseUrl.TrimEnd('/')}/teams.html?join={team.JoinToken}"
                : null;

            return new TeamRoomDto(
                team.TeamId,
                team.TeamName,
                team.StudyMode.ToString(),
                team.AccessMode.ToString(),
                membership.Role.ToString(),
                team.Members.Count,
                members,
                winner,
                activeDto,
                inviteLink,
                pendingCount,
                isOwner);
        }
        catch (AppException)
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

    public async Task SetAccessAsync(string userId, int teamId, AccessModeRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await RequireOwnerAsync(userId, teamId, cancellationToken);
            team.AccessMode = InputValidator.AccessMode(request.AccessMode);
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (AppException)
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

    public async Task<IReadOnlyList<TeamInvitationDto>> GetPendingRequestsAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireOwnerAsync(userId, teamId, cancellationToken);
            var invitations = await _uow.Teams.GetPendingInvitationsAsync(teamId, cancellationToken);
            return invitations.Select(TeamMapper.ToDto).ToList();
        }
        catch (AppException)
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

    /// <summary>
    /// Accepts a join request and adds the user to the team.
    /// </summary>
    public async Task<TeamMemberDto> AcceptRequestAsync(string userId, int teamId, int invitationId, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await RequireOwnerAsync(userId, teamId, cancellationToken);
            var invitation = await _uow.Teams.GetInvitationAsync(teamId, invitationId, cancellationToken)
                ?? throw new NotFoundException("Join request not found.");
            if (invitation.Status != InvitationStatus.Pending)
            {
                throw new ConflictException("This request has already been handled.", "request_handled");
            }

            var existing = await _uow.Teams.GetMembershipAsync(teamId, invitation.UserId, cancellationToken);
            var member = await _uow.ExecuteInTransactionAsync(async ct =>
            {
                TeamMember resolved;
                if (existing is null)
                {
                    resolved = new TeamMember
                    {
                        TeamId = teamId,
                        UserId = invitation.UserId,
                        Role = TeamRole.Member,
                        JoinedAt = _clock.UtcNow,
                        TotalCompleted = 0
                    };
                    await _uow.TeamMembers.AddAsync(resolved, ct);
                }
                else
                {
                    resolved = existing;
                }

                invitation.Status = InvitationStatus.Accepted;
                invitation.RespondedAt = _clock.UtcNow;
                await _uow.SaveChangesAsync(ct);
                return resolved;
            }, cancellationToken);

            await _notifications.NotifyRequestDecisionAsync(invitation.UserId, teamId, team.TeamName, true, cancellationToken);
            var rank = await GetMemberRankAsync(teamId, invitation.UserId, cancellationToken);
            var user = await _uow.Users.GetByIdAsync(invitation.UserId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            var memberDto = new TeamMemberDto(
                invitation.UserId, user.FullName, ApiUrls.Avatar(user.UserId, user.ProfileImage), "Member",
                member.JoinedAt, member.TotalCompleted, rank);
            await _notifier.NotifyMemberJoinedAsync(teamId, memberDto, cancellationToken);
            await _notifier.NotifyLeaderboardAsync(teamId, await GetLeaderboardCoreAsync(teamId, cancellationToken), cancellationToken);

            return memberDto;
        }
        catch (AppException)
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

    public async Task RejectRequestAsync(string userId, int teamId, int invitationId, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await RequireOwnerAsync(userId, teamId, cancellationToken);
            var invitation = await _uow.Teams.GetInvitationAsync(teamId, invitationId, cancellationToken)
                ?? throw new NotFoundException("Join request not found.");
            if (invitation.Status != InvitationStatus.Pending)
            {
                throw new ConflictException("This request has already been handled.", "request_handled");
            }

            invitation.Status = InvitationStatus.Rejected;
            invitation.RespondedAt = _clock.UtcNow;
            await _uow.SaveChangesAsync(cancellationToken);
            await _notifications.NotifyRequestDecisionAsync(invitation.UserId, teamId, team.TeamName, false, cancellationToken);
        }
        catch (AppException)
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

    /// <summary>
    /// Removes the user from a team and handles ownership transfer.
    /// </summary>
    public async Task<MessageResponse> LeaveTeamAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await _uow.Teams.GetWithMembersAsync(teamId, cancellationToken)
                ?? throw new NotFoundException("Team not found.");
            var membership = team.Members.FirstOrDefault(m => m.UserId == userId)
                ?? throw new ForbiddenException("You are not a member of this team.");

            var active = await _uow.Sessions.GetActiveForTeamAsync(teamId, cancellationToken);
            string? newHostId = null;
            var hostChanged = false;
            var hostNeedsTransfer = active is not null && active.HostUserId == userId;

            var teamDeleted = await _uow.ExecuteInTransactionAsync(async ct =>
            {
                if (active is not null)
                {
                    var participant = await _uow.Sessions.GetParticipantAsync(active.SessionId, userId, ct);
                    if (participant is not null)
                    {
                        participant.LeftAt = _clock.UtcNow;
                    }

                    if (hostNeedsTransfer)
                    {
                        var participants = await _uow.Sessions.GetParticipantsAsync(active.SessionId, ct);
                        var nextHost = participants
                            .Where(p => p.UserId != userId && p.LeftAt is null)
                            .OrderBy(p => p.JoinedAt)
                            .ThenBy(p => p.ParticipantId)
                            .FirstOrDefault();
                        active.HostUserId = nextHost?.UserId;
                        newHostId = active.HostUserId;
                        hostChanged = true;
                    }
                }

                if (team.OwnerId == userId)
                {
                    var remaining = team.Members
                        .Where(m => m.UserId != userId)
                        .OrderBy(m => m.JoinedAt)
                        .ThenBy(m => m.TeamMemberId)
                        .ToList();

                    if (remaining.Count == 0)
                    {
                        _uow.Teams.Remove(team);
                        await _uow.SaveChangesAsync(ct);
                        return true;
                    }

                    var newOwner = remaining[0];
                    team.OwnerId = newOwner.UserId;
                    newOwner.Role = TeamRole.Owner;
                    if (active is not null && hostNeedsTransfer && newHostId is null)
                    {
                        var newOwnerParticipant = await _uow.Sessions.GetParticipantAsync(active.SessionId, newOwner.UserId, ct);
                        if (newOwnerParticipant is not null && newOwnerParticipant.LeftAt is null)
                        {
                            active.HostUserId = newOwner.UserId;
                            newHostId = newOwner.UserId;
                            hostChanged = true;
                        }
                    }
                }

                _uow.TeamMembers.Remove(membership);
                await _uow.SaveChangesAsync(ct);
                return false;
            }, cancellationToken);

            if (teamDeleted)
            {
                return new MessageResponse(CultureText.T("You left and the team was deleted because it had no other members.", "لقد غادرت، وتم حذف الفريق لأنه لم يتبق به أعضاء آخرون."));
            }

            await _notifier.NotifyMemberLeftAsync(teamId, userId, cancellationToken);
            if (hostChanged && active is not null)
            {
                await _notifier.NotifyHostChangedAsync(active.SessionId, newHostId ?? string.Empty, cancellationToken);
            }

            await _notifier.NotifyLeaderboardAsync(teamId, await GetLeaderboardCoreAsync(teamId, cancellationToken), cancellationToken);
            return new MessageResponse(CultureText.T("You left the team.", "لقد غادرت الفريق."));
        }
        catch (AppException)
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

    /// <summary>
    /// Gets the messages for the team.
    /// </summary>
    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(string userId, int teamId, int? before, int limit, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var messages = await _uow.Teams.GetMessagesAsync(teamId, before, limit, cancellationToken);
            return messages.Select(TeamMapper.ToDto).ToList();
        }
        catch (AppException)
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

    /// <summary>
    /// Sends a new message.
    /// </summary>
    public async Task<MessageDto> SendMessageAsync(string userId, int teamId, SendMessageRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var (content, attachmentUrl, attachmentName, attachmentKind) = InputValidator.Message(
                request.Content, request.AttachmentUrl, request.AttachmentName, request.AttachmentKind, 1000);
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            var message = new TeamMessage
            {
                TeamId = teamId,
                SenderId = userId,
                Content = content,
                AttachmentUrl = attachmentUrl,
                AttachmentName = attachmentName,
                AttachmentKind = attachmentKind,
                SentAt = _clock.UtcNow,
                Sender = user
            };
            await _uow.TeamMessages.AddAsync(message, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            var dto = new MessageDto(message.MessageId, teamId, userId, user.FullName, content, message.SentAt, attachmentUrl, attachmentName, attachmentKind);
            var active = await _uow.Sessions.GetActiveForTeamAsync(teamId, cancellationToken);
            await _notifier.NotifyTeamMessageAsync(teamId, active?.SessionId, dto, cancellationToken);
            return dto;
        }
        catch (AppException)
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

    public async Task<IReadOnlyList<TeamTaskDto>> GetTeamTasksAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var tasks = await _uow.Teams.GetTasksAsync(teamId, cancellationToken);
            return tasks.Select(TeamMapper.ToDto).ToList();
        }
        catch (AppException)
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

    public async Task<TeamTaskDto> CreateTeamTaskAsync(string userId, int teamId, CreateTeamTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var task = new TeamTask
            {
                TeamId = teamId,
                Title = InputValidator.RequiredText(request.Title, "Title", 1, 200),
                Priority = InputValidator.Priority(request.Priority),
                IsDone = false,
                CreatedAt = _clock.UtcNow
            };
            await _uow.TeamTasks.AddAsync(task, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
            await BroadcastSharedBoxAsync(teamId, cancellationToken);
            return TeamMapper.ToDto(task);
        }
        catch (AppException)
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

    public async Task<TeamTaskDto> UpdateTeamTaskAsync(string userId, int teamId, int teamTaskId, UpdateTeamTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var task = await _uow.Teams.GetTaskAsync(teamId, teamTaskId, cancellationToken)
                ?? throw new NotFoundException("Team task not found.");

            if (request.Title is not null)
            {
                task.Title = InputValidator.RequiredText(request.Title, "Title", 1, 200);
            }

            if (request.Priority is not null)
            {
                task.Priority = InputValidator.Priority(request.Priority);
            }

            if (request.IsDone.HasValue)
            {
                task.IsDone = request.IsDone.Value;
                task.CompletedAt = request.IsDone.Value ? _clock.UtcNow : null;
            }

            await _uow.SaveChangesAsync(cancellationToken);
            await BroadcastSharedBoxAsync(teamId, cancellationToken);
            return TeamMapper.ToDto(task);
        }
        catch (AppException)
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

    /// <summary>
    /// Owner hands a task to one member with a priority he sets. Sending a
    /// TeamTaskId reassigns an existing card instead of creating a new one.
    /// </summary>
    public async Task<TeamTaskDto> AssignTaskAsync(string userId, int teamId, AssignTeamTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var team = await RequireOwnerAsync(userId, teamId, cancellationToken);
            var assigneeId = request.AssigneeUserId?.Trim();
            if (string.IsNullOrWhiteSpace(assigneeId))
            {
                throw new ValidationException("Choose the member this task is for.", new { field = "assigneeUserId" });
            }

            if (await _uow.Teams.GetMembershipAsync(teamId, assigneeId, cancellationToken) is null)
            {
                throw new NotFoundException("Member not found in this team.");
            }

            var assignee = await _uow.Users.GetByIdAsync(assigneeId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            var assigner = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            var priority = InputValidator.Priority(request.Priority);
            var now = _clock.UtcNow;

            TeamTask task;
            if (request.TeamTaskId.HasValue)
            {
                task = await _uow.Teams.GetTaskAsync(teamId, request.TeamTaskId.Value, cancellationToken)
                    ?? throw new NotFoundException("Team task not found.");
                if (request.Title is not null)
                {
                    task.Title = InputValidator.RequiredText(request.Title, "Title", 1, 200);
                }

                task.Priority = priority;
                task.MemberPriority = null;
                task.RespondedAt = null;
            }
            else
            {
                task = new TeamTask
                {
                    TeamId = teamId,
                    Title = InputValidator.RequiredText(request.Title, "Title", 1, 200),
                    Priority = priority,
                    IsDone = false,
                    CreatedAt = now
                };
                await _uow.TeamTasks.AddAsync(task, cancellationToken);
            }

            task.AssignedToUserId = assigneeId;
            task.AssignedTo = assignee;
            task.AssignedByUserId = userId;
            task.AssignedBy = assigner;
            task.AssignmentStatus = TaskAssignmentStatus.Pending;
            task.AssignedAt = now;
            await _uow.SaveChangesAsync(cancellationToken);

            await SafeNotifyAssignedAsync(assigneeId, assigner.FullName, team.TeamName, task.Title, teamId, cancellationToken);
            await BroadcastSharedBoxAsync(teamId, cancellationToken);
            return TeamMapper.ToDto(task);
        }
        catch (AppException)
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

    /// <summary>The assignee accepts or rejects a task the owner handed to him.</summary>
    public async Task<TeamTaskDto> RespondToAssignedTaskAsync(string userId, int teamId, int teamTaskId, RespondTeamTaskRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var task = await _uow.Teams.GetTaskAsync(teamId, teamTaskId, cancellationToken)
                ?? throw new NotFoundException("Team task not found.");
            EnsureOwnAssignment(task, userId);

            var action = request.Action?.Trim().ToLowerInvariant();
            var now = _clock.UtcNow;
            switch (action)
            {
                case "accept":
                    task.AssignmentStatus = TaskAssignmentStatus.Accepted;
                    task.RespondedAt = now;
                    if (request.Priority is not null)
                    {
                        task.MemberPriority = InputValidator.Priority(request.Priority);
                    }

                    break;
                case "reject":
                    task.AssignmentStatus = TaskAssignmentStatus.Rejected;
                    task.RespondedAt = now;
                    task.MemberPriority = null;
                    break;
                default:
                    throw new ValidationException("Action must be accept or reject.", new { field = "action" });
            }

            await _uow.SaveChangesAsync(cancellationToken);
            await BroadcastSharedBoxAsync(teamId, cancellationToken);
            return TeamMapper.ToDto(task);
        }
        catch (AppException)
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

    /// <summary>
    /// After accepting, the member sets the priority that matters to him. The
    /// owner's priority stays untouched so both can be compared.
    /// </summary>
    public async Task<TeamTaskDto> SetMyTaskPriorityAsync(string userId, int teamId, int teamTaskId, SetTeamTaskPriorityRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var task = await _uow.Teams.GetTaskAsync(teamId, teamTaskId, cancellationToken)
                ?? throw new NotFoundException("Team task not found.");
            EnsureOwnAssignment(task, userId);
            if (task.AssignmentStatus != TaskAssignmentStatus.Accepted)
            {
                throw new ValidationException("Accept the task before setting your own priority.");
            }

            task.MemberPriority = InputValidator.Priority(request.Priority);
            await _uow.SaveChangesAsync(cancellationToken);
            await BroadcastSharedBoxAsync(teamId, cancellationToken);
            return TeamMapper.ToDto(task);
        }
        catch (AppException)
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

    public async Task DeleteTeamTaskAsync(string userId, int teamId, int teamTaskId, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            var task = await _uow.Teams.GetTaskAsync(teamId, teamTaskId, cancellationToken)
                ?? throw new NotFoundException("Team task not found.");
            _uow.TeamTasks.Remove(task);
            await _uow.SaveChangesAsync(cancellationToken);
            await BroadcastSharedBoxAsync(teamId, cancellationToken);
        }
        catch (AppException)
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

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        try
        {
            await RequireMemberAsync(userId, teamId, cancellationToken);
            return await GetLeaderboardCoreAsync(teamId, cancellationToken);
        }
        catch (AppException)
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

    private async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardCoreAsync(int teamId, CancellationToken cancellationToken)
    {
        var members = await _uow.Teams.GetLeaderboardAsync(teamId, cancellationToken);
        var ranked = RankingCalculator.Rank(members, m => m.TotalCompleted);
        return ranked.Select(r => TeamMapper.ToLeaderboardDto(r.Item, r.Rank)).ToList();
    }

    private async Task<int> GetMemberRankAsync(int teamId, string userId, CancellationToken cancellationToken)
    {
        var leaderboard = await GetLeaderboardCoreAsync(teamId, cancellationToken);
        return leaderboard.FirstOrDefault(e => e.UserId == userId)?.Rank ?? 0;
    }

    private async Task<Team> RequireMemberAsync(string userId, int teamId, CancellationToken cancellationToken)
    {
        var team = await _uow.Teams.GetWithOwnerAsync(teamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");
        var membership = await _uow.Teams.GetMembershipAsync(teamId, userId, cancellationToken);
        if (membership is null)
        {
            throw new ForbiddenException("Only team members can do this.");
        }

        return team;
    }

    private async Task<Team> RequireOwnerAsync(string userId, int teamId, CancellationToken cancellationToken)
    {
        var team = await _uow.Teams.GetWithOwnerAsync(teamId, cancellationToken)
            ?? throw new NotFoundException("Team not found.");
        if (team.OwnerId != userId)
        {
            throw new ForbiddenException("Only the team owner can do this.");
        }

        return team;
    }

    private static void EnsureOwnAssignment(TeamTask task, string userId)
    {
        if (task.AssignedToUserId is null || task.AssignmentStatus is null)
        {
            throw new ValidationException("This task is not assigned to anyone.");
        }

        if (task.AssignedToUserId != userId)
        {
            throw new ForbiddenException("Only the member this task is assigned to can respond to it.");
        }
    }

    private async Task SafeNotifyAssignedAsync(string assigneeId, string assignerName, string teamName, string taskTitle, int teamId, CancellationToken cancellationToken)
    {
        try
        {
            await _notifications.NotifyTaskAssignedAsync(assigneeId, assignerName, teamName, taskTitle, teamId, cancellationToken);
        }
        catch (System.Exception)
        {
            // A missed notification must not fail the assignment itself.
        }
    }

    private async Task BroadcastSharedBoxAsync(int teamId, CancellationToken cancellationToken)
    {
        var tasks = (await _uow.Teams.GetTasksAsync(teamId, cancellationToken)).Select(TeamMapper.ToDto).ToList();
        await _notifier.NotifyTeamTasksChangedAsync(teamId, tasks, cancellationToken);

        var active = await _uow.Sessions.GetActiveForTeamAsync(teamId, cancellationToken);
        if (active is null)
        {
            return;
        }

        await _notifier.NotifySharedBoxChangedAsync(active.SessionId, tasks, cancellationToken);
    }
}

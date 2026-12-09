namespace FocusFlow.BLL.Services.Implementations.Accounts;

public class ProfileService : IProfileService
{
    private static readonly HashSet<string> AvatarExtensions = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg" };
    private static readonly Dictionary<string, string> AvatarContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;
    private readonly ILogger<ProfileService> Logger;
    private readonly ICommunityCleanupService _community;
    private readonly PasswordHasher<User> _hasher = new();

    public ProfileService(IUnitOfWork uow, IFileStorage storage, ILogger<ProfileService> logger, ICommunityCleanupService community)
    {
        _uow = uow;
        _storage = storage;
        Logger = logger;
        _community = community;
    }

    public async Task<ProfileDto> GetProfileAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            return ProfileMapper.ToDto(user);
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

    public async Task<ProfileDto> UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            if (request.FullName is not null)
            {
                user.FullName = InputValidator.RequiredText(request.FullName, "Full name", 2, 100);
            }

            if (request.EmailNotificationsEnabled.HasValue)
            {
                user.EmailNotificationsEnabled = request.EmailNotificationsEnabled.Value;
            }

            await _uow.SaveChangesAsync(cancellationToken);
            return ProfileMapper.ToDto(user);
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
    /// Validates and saves a new profile picture for the user.
    /// </summary>
    public async Task<ProfileDto> UploadPictureAsync(string userId, FileUpload file, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AvatarExtensions.Contains(extension))
            {
                throw new ValidationException("Profile pictures must be PNG or JPG.", new { field = "file" });
            }

            if (file.Length <= 0 || file.Length > 2 * 1024 * 1024)
            {
                throw new ValidationException("Profile pictures must be no more than 2 MB.", new { field = "file" });
            }

            if (!string.IsNullOrWhiteSpace(file.ContentType) &&
                AvatarContentTypes.TryGetValue(extension, out var expected) &&
                !string.Equals(file.ContentType, expected, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("The picture content type does not match its extension.", new { field = "file" });
            }

            var oldPath = user.ProfileImage;
            var path = await _storage.SaveAvatarAsync(userId, file, cancellationToken);
            user.ProfileImage = path;
            await _uow.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(oldPath) && !string.Equals(oldPath, path, StringComparison.OrdinalIgnoreCase))
            {
                await _storage.DeleteAsync(oldPath, cancellationToken);
            }

            return ProfileMapper.ToDto(user);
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
    /// Opens the user's profile picture for download.
    /// </summary>
    public async Task<FileDownloadResult> GetPictureAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            if (string.IsNullOrWhiteSpace(user.ProfileImage))
            {
                throw new NotFoundException("This user has no profile picture.");
            }

            var result = await _storage.OpenReadAsync(
                user.ProfileImage,
                _storage.GetContentType(user.ProfileImage),
                $"avatar{Path.GetExtension(user.ProfileImage)}",
                cancellationToken)
                ?? throw new NotFoundException("Profile picture not found.");
            return result;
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
    /// Checks the password and permanently deletes the user's account and data.
    /// </summary>
    public async Task DeleteAccountAsync(string userId, DeleteAccountRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            var verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password ?? string.Empty);
            if (verification == PasswordVerificationResult.Failed)
            {
                throw new ValidationException("Password is incorrect.", new { field = "password" });
            }

            var libraryItems = await _uow.Library.Query().Where(l => l.UserId == userId).ToListAsync(cancellationToken);
            var libraryPaths = libraryItems.Select(l => l.FilePath).ToList();
            var avatarPath = user.ProfileImage;
            var deletedTeamIds = new HashSet<int>();
            var deletedSessionIds = new HashSet<int>();

            await _uow.ExecuteInTransactionAsync(async ct =>
            {
            await _community.PurgeUserDataAsync(userId, ct);

            var ownedTeams = await _uow.Teams.Query()
                .Include(t => t.Members)
                .Where(t => t.OwnerId == userId)
                .ToListAsync(cancellationToken);

            foreach (var team in ownedTeams)
            {
                var remaining = team.Members
                    .Where(m => m.UserId != userId)
                    .OrderBy(m => m.JoinedAt)
                    .ThenBy(m => m.TeamMemberId)
                    .ToList();

                if (remaining.Count == 0)
                {
                    deletedTeamIds.Add(team.TeamId);
                    _uow.Teams.Remove(team);
                    continue;
                }

                var newOwner = remaining[0];
                team.OwnerId = newOwner.UserId;
                newOwner.Role = TeamRole.Owner;

                var active = await _uow.Sessions.Query()
                    .Include(s => s.Participants)
                    .FirstOrDefaultAsync(s => s.TeamId == team.TeamId && s.Status == SessionStatus.Active, cancellationToken);
                if (active is not null && active.HostUserId == userId)
                {
                    var next = active.Participants
                        .Where(p => p.UserId != userId && p.LeftAt is null)
                        .OrderBy(p => p.JoinedAt)
                        .ThenBy(p => p.ParticipantId)
                        .FirstOrDefault();
                    active.HostUserId = next?.UserId ?? newOwner.UserId;
                }
            }

            var startedSessions = await _uow.Sessions.Query()
                .Include(s => s.Participants)
                .Where(s => s.StartedBy == userId)
                .ToListAsync(cancellationToken);

            foreach (var session in startedSessions)
            {
                if (session.TeamId.HasValue && deletedTeamIds.Contains(session.TeamId.Value))
                {
                    deletedSessionIds.Add(session.SessionId);
                    continue;
                }

                if (session.TeamId is null)
                {
                    deletedSessionIds.Add(session.SessionId);
                    _uow.Sessions.Remove(session);
                    continue;
                }

                var replacement = session.HostUserId is not null && session.HostUserId != userId
                    ? session.HostUserId
                    : session.Participants
                        .Where(p => p.UserId != userId)
                        .OrderBy(p => p.JoinedAt)
                        .Select(p => (string?)p.UserId)
                        .FirstOrDefault();

                if (replacement is null)
                {
                    var team = await _uow.Teams.GetWithOwnerAsync(session.TeamId.Value, cancellationToken);
                    if (team is not null && team.OwnerId != userId)
                    {
                        replacement = team.OwnerId;
                    }
                }

                if (replacement is null)
                {
                    deletedSessionIds.Add(session.SessionId);
                    _uow.Sessions.Remove(session);
                    continue;
                }

                if (session.HostUserId == userId)
                {
                    session.HostUserId = replacement;
                }

                session.StartedBy = replacement;
            }

            var hostedSessions = await _uow.Sessions.Query()
                .Include(s => s.Participants)
                .Where(s => s.HostUserId == userId && s.StartedBy != userId)
                .ToListAsync(cancellationToken);

            foreach (var session in hostedSessions)
            {
                if (session.TeamId.HasValue && deletedTeamIds.Contains(session.TeamId.Value))
                {
                    continue;
                }

                if (deletedSessionIds.Contains(session.SessionId))
                {
                    continue;
                }

                var next = session.Participants
                    .Where(p => p.UserId != userId && p.LeftAt is null)
                    .OrderBy(p => p.JoinedAt)
                    .ThenBy(p => p.ParticipantId)
                    .FirstOrDefault();
                if (next is not null)
                {
                    session.HostUserId = next.UserId;
                }
                else if (session.TeamId.HasValue)
                {
                    var team = await _uow.Teams.GetWithOwnerAsync(session.TeamId.Value, cancellationToken);
                    session.HostUserId = team is null || team.OwnerId == userId ? null : team.OwnerId;
                }
                else
                {
                    session.HostUserId = null;
                }
            }

            var participants = await _uow.Participants.Query()
                .Where(p => p.UserId == userId)
                .ToListAsync(cancellationToken);
            var participantSessionIds = participants.Select(p => p.SessionId).Distinct().ToList();
            var sessionTeams = await _uow.Sessions.Query()
                .Where(s => participantSessionIds.Contains(s.SessionId))
                .Select(s => new { s.SessionId, s.TeamId })
                .ToListAsync(cancellationToken);
            var sessionTeamMap = sessionTeams.ToDictionary(s => s.SessionId, s => s.TeamId);

            foreach (var participant in participants)
            {
                if (deletedSessionIds.Contains(participant.SessionId))
                {
                    continue;
                }

                if (sessionTeamMap.TryGetValue(participant.SessionId, out var teamId) &&
                    teamId.HasValue && deletedTeamIds.Contains(teamId.Value))
                {
                    continue;
                }

                _uow.Participants.Remove(participant);
            }

            var messages = await _uow.TeamMessages.Query()
                .Where(m => m.SenderId == userId)
                .ToListAsync(cancellationToken);
            foreach (var message in messages.Where(m => !deletedTeamIds.Contains(m.TeamId)))
            {
                _uow.TeamMessages.Remove(message);
            }

            var invitations = await _uow.TeamInvitations.Query()
                .Where(i => i.UserId == userId)
                .ToListAsync(cancellationToken);
            foreach (var invitation in invitations.Where(i => !deletedTeamIds.Contains(i.TeamId)))
            {
                _uow.TeamInvitations.Remove(invitation);
            }

            var memberships = await _uow.TeamMembers.Query()
                .Where(m => m.UserId == userId)
                .ToListAsync(cancellationToken);
            foreach (var membership in memberships.Where(m => !deletedTeamIds.Contains(m.TeamId)))
            {
                _uow.TeamMembers.Remove(membership);
            }

            var notifications = await _uow.Notifications.Query()
                .Where(n => n.UserId == userId)
                .ToListAsync(cancellationToken);
            _uow.Notifications.RemoveRange(notifications);

            _uow.Library.RemoveRange(libraryItems);

            var goals = await _uow.Goals.Query().Where(g => g.UserId == userId).ToListAsync(cancellationToken);
            _uow.Goals.RemoveRange(goals);

            var tokens = await _uow.UserTokens.Query().Where(t => t.UserId == userId).ToListAsync(cancellationToken);
            _uow.UserTokens.RemoveRange(tokens);

            var tasks = await _uow.Tasks.Query().Where(t => t.UserId == userId).ToListAsync(cancellationToken);
            _uow.Tasks.RemoveRange(tasks);

            _uow.Users.Remove(user);
            await _uow.SaveChangesAsync(cancellationToken);
            }, cancellationToken);

            foreach (var path in libraryPaths)
            {
                await DeleteFileQuietlyAsync(path, cancellationToken);
            }

            if (!string.IsNullOrWhiteSpace(avatarPath))
            {
                await DeleteFileQuietlyAsync(avatarPath, cancellationToken);
            }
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

    private async Task DeleteFileQuietlyAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            await _storage.DeleteAsync(path, cancellationToken);
        }
        catch (System.Exception ex)
        {
            Logger.LogWarning(ex, "Could not delete stored file {Path} while deleting an account.", path);
        }
    }
}

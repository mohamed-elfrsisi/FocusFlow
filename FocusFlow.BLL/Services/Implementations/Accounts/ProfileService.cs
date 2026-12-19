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

    private const int MaxPictureBytes = 2 * 1024 * 1024;
    private const int MaxBioLength = 190;
    private const int MaxNoteLength = 280;

    private readonly IUnitOfWork _uow;
    private readonly IFileStorage _storage;
    private readonly ILogger<ProfileService> Logger;
    private readonly ICommunityCleanupService _community;
    private readonly IPresenceTracker _presence;
    private readonly INicknameService _nicknames;
    private readonly IClock _clock;
    private readonly PasswordHasher<User> _hasher = new();

    public ProfileService(
        IUnitOfWork uow,
        IFileStorage storage,
        ILogger<ProfileService> logger,
        ICommunityCleanupService community,
        IPresenceTracker presence,
        INicknameService nicknames,
        IClock clock)
    {
        _uow = uow;
        _storage = storage;
        Logger = logger;
        _community = community;
        _presence = presence;
        _nicknames = nicknames;
        _clock = clock;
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

            if (request.Bio is not null)
            {
                user.Bio = NormalizeBio(request.Bio);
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

            ValidatePicture(file, "Profile pictures");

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

            // Notes the user wrote about others, and notes others wrote about them, would block
            // the delete through their foreign keys, so both directions go first.
            var notes = await _uow.UserNotes.Query()
                .Where(n => n.OwnerId == userId || n.TargetUserId == userId)
                .ToListAsync(cancellationToken);
            _uow.UserNotes.RemoveRange(notes);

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

    /// <summary>
    /// Builds the profile card a viewer sees for another user: identity, badges, bio,
    /// member-since date, linked sign-in providers and the viewer's own private note.
    /// A blocked relationship (either direction) reads as "not found" so the page cannot
    /// be used to confirm that an account exists.
    /// </summary>
    public async Task<PublicProfileDto> GetPublicProfileAsync(string viewerId, string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            if (!user.IsActive)
            {
                throw new NotFoundException("User not found.");
            }

            var blocked = await _uow.UserBlocks.AnyAsync(
                b => (b.UserId == viewerId && b.BlockedUserId == user.UserId) ||
                     (b.UserId == user.UserId && b.BlockedUserId == viewerId),
                cancellationToken);
            if (blocked)
            {
                throw new NotFoundException("This profile is not available.");
            }

            var isSelf = string.Equals(viewerId, user.UserId, StringComparison.Ordinal);

            var nicknames = await _nicknames.EnsureForUsersAsync(new[] { user.UserId }, cancellationToken);
            var nickname = nicknames.TryGetValue(user.UserId, out var generated) ? generated : user.Nickname;

            var friendship = isSelf ? null : await _uow.Friendships.FindBetweenAsync(viewerId, user.UserId, cancellationToken);
            var relationship = Relationship(isSelf, viewerId, friendship);

            var logins = await _uow.ExternalLogins.FindAsync(l => l.UserId == user.UserId, cancellationToken);
            var connections = logins
                .Select(l => l.Provider)
                .Where(provider => !string.IsNullOrWhiteSpace(provider))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string? note = null;
            if (!isSelf)
            {
                var row = await _uow.UserNotes.FirstOrDefaultAsync(
                    n => n.OwnerId == viewerId && n.TargetUserId == user.UserId, cancellationToken);
                note = row?.Body;
            }

            var friendshipId = relationship is "friends" or "requested" or "incoming" && friendship is not null
                ? friendship.FriendshipId
                : (int?)null;

            return new PublicProfileDto(
                user.UserId,
                user.FullName,
                nickname,
                ApiUrls.Avatar(user.UserId, user.ProfileImage),
                ApiUrls.Cover(user.UserId, user.CoverImage),
                user.Bio,
                user.CreatedAt,
                user.Role.ToString(),
                user.EmailVerified,
                _presence.IsOnline(user.UserId),
                relationship,
                friendshipId,
                connections,
                note);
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
    /// Saves the viewer's private note about another user. An empty body removes the note.
    /// Returns the stored text, or null when the note was removed.
    /// </summary>
    public async Task<string?> SaveNoteAsync(string ownerId, string userId, SaveProfileNoteRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.Equals(ownerId, userId, StringComparison.Ordinal))
            {
                throw new ValidationException("You cannot add a note to your own profile.", new { field = "body" });
            }

            if (await _uow.Users.GetByIdAsync(userId, cancellationToken) is null)
            {
                throw new NotFoundException("User not found.");
            }

            var body = request.Body?.Trim() ?? string.Empty;
            if (body.Length > MaxNoteLength)
            {
                throw new ValidationException($"A note can be at most {MaxNoteLength} characters.", new { field = "body" });
            }

            var existing = await _uow.UserNotes.FirstOrDefaultAsync(
                n => n.OwnerId == ownerId && n.TargetUserId == userId, cancellationToken);

            if (body.Length == 0)
            {
                if (existing is not null)
                {
                    _uow.UserNotes.Remove(existing);
                    await _uow.SaveChangesAsync(cancellationToken);
                }

                return null;
            }

            if (existing is null)
            {
                await _uow.UserNotes.AddAsync(new UserNote
                {
                    OwnerId = ownerId,
                    TargetUserId = userId,
                    Body = body,
                    UpdatedAt = _clock.UtcNow
                }, cancellationToken);
            }
            else
            {
                existing.Body = body;
                existing.UpdatedAt = _clock.UtcNow;
                _uow.UserNotes.Update(existing);
            }

            await _uow.SaveChangesAsync(cancellationToken);
            return body;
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
    /// Validates and saves a new cover banner for the user, replacing the previous one.
    /// </summary>
    public async Task<ProfileDto> UploadCoverAsync(string userId, FileUpload file, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            ValidatePicture(file, "Profile covers");

            var oldPath = user.CoverImage;
            var path = await _storage.SaveCoverAsync(userId, file, cancellationToken);
            user.CoverImage = path;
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
    /// Opens the user's cover banner for download.
    /// </summary>
    public async Task<FileDownloadResult> GetCoverAsync(string userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");
            if (string.IsNullOrWhiteSpace(user.CoverImage))
            {
                throw new NotFoundException("This user has no cover picture.");
            }

            return await _storage.OpenReadAsync(
                user.CoverImage,
                _storage.GetContentType(user.CoverImage),
                $"cover{Path.GetExtension(user.CoverImage)}",
                cancellationToken)
                ?? throw new NotFoundException("Cover picture not found.");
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

    private static string Relationship(bool isSelf, string viewerId, Friendship? friendship)
    {
        if (isSelf)
        {
            return "self";
        }

        if (friendship is null || friendship.Status == FriendshipStatus.Declined)
        {
            return "none";
        }

        if (friendship.Status == FriendshipStatus.Accepted)
        {
            return "friends";
        }

        return friendship.RequesterId == viewerId ? "requested" : "incoming";
    }

    private static string? NormalizeBio(string? bio)
    {
        var text = bio?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (text.Length > MaxBioLength)
        {
            throw new ValidationException($"Bio must be {MaxBioLength} characters or fewer.", new { field = "bio" });
        }

        return text;
    }

    private static void ValidatePicture(FileUpload file, string subject)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AvatarExtensions.Contains(extension))
        {
            throw new ValidationException($"{subject} must be PNG or JPG.", new { field = "file" });
        }

        if (file.Length <= 0 || file.Length > MaxPictureBytes)
        {
            throw new ValidationException($"{subject} must be no more than 2 MB.", new { field = "file" });
        }

        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            AvatarContentTypes.TryGetValue(extension, out var expected) &&
            !string.Equals(file.ContentType, expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("The picture content type does not match its extension.", new { field = "file" });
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

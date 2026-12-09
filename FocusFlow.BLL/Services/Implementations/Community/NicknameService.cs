namespace FocusFlow.BLL.Services.Implementations.Community;

public class NicknameService : INicknameService
{
    private readonly IUnitOfWork _uow;

    public NicknameService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<NicknameDto> GetOrCreateAsync(string userId, CancellationToken cancellationToken = default)
    {
        var map = await EnsureForUsersAsync(new[] { userId }, cancellationToken);
        return new NicknameDto(map.TryGetValue(userId, out var nickname) ? nickname : null);
    }

    public async Task<NicknameDto> SetAsync(string userId, SetNicknameRequest request, CancellationToken cancellationToken = default)
    {
        var nickname = NicknameValidator.Validate(request.Nickname);
        var lowered = nickname.ToLower();
        if (await _uow.Users.AnyAsync(u => u.UserId != userId && u.Nickname != null && u.Nickname.ToLower() == lowered, cancellationToken))
        {
            throw new ConflictException("That nickname is already taken.", "nickname_taken");
        }

        var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");
        user.Nickname = nickname;
        await _uow.SaveChangesAsync(cancellationToken);
        return new NicknameDto(nickname);
    }

    public async Task<IReadOnlyDictionary<string, string>> EnsureForUsersAsync(IReadOnlyCollection<string> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();
        var users = await _uow.Users.Query().Where(u => ids.Contains(u.UserId)).ToListAsync(cancellationToken);
        var changed = false;
        foreach (var user in users.Where(u => string.IsNullOrEmpty(u.Nickname) && u.IsActive))
        {
            user.Nickname = await GenerateAsync(user.FullName, cancellationToken);
            changed = true;
        }

        if (changed)
        {
            await _uow.SaveChangesAsync(cancellationToken);
        }

        return users.Where(u => !string.IsNullOrEmpty(u.Nickname)).ToDictionary(u => u.UserId, u => u.Nickname!);
    }

    private async Task<string> GenerateAsync(string fullName, CancellationToken cancellationToken)
    {
        var first = new string((fullName ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?
            .Where(char.IsLetterOrDigit).Take(16).ToArray() ?? Array.Empty<char>()).ToLowerInvariant();
        if (first.Length < 2)
        {
            first = "user";
        }

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var candidate = $"{first}_{RandomNumberGenerator.GetInt32(1000, 10000)}";
            var lowered = candidate.ToLower();
            if (!await _uow.Users.AnyAsync(u => u.Nickname != null && u.Nickname.ToLower() == lowered, cancellationToken))
            {
                return candidate;
            }
        }

        return $"user_{Guid.NewGuid().ToString("N")[..10]}";
    }
}

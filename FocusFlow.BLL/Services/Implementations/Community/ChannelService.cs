using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace FocusFlow.BLL.Services.Implementations.Community;

public class ChannelService : IChannelService
{
    private const int MaxCategories = 20;
    private const int MaxChannels = 60;
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> SeedLocks = new();
    private static readonly Regex NamePattern = new(@"^[\p{L}\p{N}\-_ ]+$", RegexOptions.Compiled);

    private readonly IUnitOfWork _uow;
    private readonly ITeamAccessGuard _guard;
    private readonly IClock _clock;
    private readonly ICommunityNotifier _notifier;

    public ChannelService(IUnitOfWork uow, ITeamAccessGuard guard, IClock clock, ICommunityNotifier notifier)
    {
        _uow = uow;
        _guard = guard;
        _clock = clock;
        _notifier = notifier;
    }

    public async Task<ChannelLayoutDto> GetLayoutAsync(string userId, int teamId, CancellationToken cancellationToken = default)
    {
        var member = await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        await EnsureDefaultsAsync(member.Team, cancellationToken);
        return await BuildLayoutAsync(teamId, member.Role == TeamRole.Owner, cancellationToken);
    }

    public async Task<ChannelCategoryDto> CreateCategoryAsync(string userId, int teamId, CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(userId, teamId, cancellationToken);
        var name = InputValidator.RequiredText(request.Name, "Category name", 1, 60);
        if (await _uow.ChannelCategories.CountAsync(c => c.TeamId == teamId, cancellationToken) >= MaxCategories)
        {
            throw new ConflictException($"A team can have at most {MaxCategories} categories.", "category_limit");
        }

        var category = new ChannelCategory
        {
            TeamId = teamId,
            Name = name,
            Position = await _uow.Channels.NextCategoryPositionAsync(teamId, cancellationToken),
            CreatedAt = _clock.UtcNow
        };
        await _uow.ChannelCategories.AddAsync(category, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyLayoutChangedAsync(teamId, cancellationToken);
        return new ChannelCategoryDto(category.CategoryId, teamId, category.Name, category.Position, Array.Empty<ChannelDto>());
    }

    public async Task<ChannelCategoryDto> RenameCategoryAsync(string userId, int teamId, int categoryId, RenameCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(userId, teamId, cancellationToken);
        var category = await _uow.Channels.GetCategoryAsync(teamId, categoryId, cancellationToken)
            ?? throw new NotFoundException("Category not found.");
        category.Name = InputValidator.RequiredText(request.Name, "Category name", 1, 60);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyLayoutChangedAsync(teamId, cancellationToken);
        return new ChannelCategoryDto(category.CategoryId, teamId, category.Name, category.Position, Array.Empty<ChannelDto>());
    }

    public async Task DeleteCategoryAsync(string userId, int teamId, int categoryId, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(userId, teamId, cancellationToken);
        var category = await _uow.Channels.GetCategoryAsync(teamId, categoryId, cancellationToken)
            ?? throw new NotFoundException("Category not found.");

        // Channels survive the category: they move to the uncategorized list.
        var channels = await _uow.Channels.Query().Where(c => c.TeamId == teamId && c.CategoryId == categoryId).ToListAsync(cancellationToken);
        foreach (var channel in channels)
        {
            channel.CategoryId = null;
        }

        _uow.ChannelCategories.Remove(category);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyLayoutChangedAsync(teamId, cancellationToken);
    }

    public async Task<ChannelDto> CreateChannelAsync(string userId, int teamId, CreateChannelRequest request, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(userId, teamId, cancellationToken);
        var type = ParseType(request.Type);
        var name = NormalizeName(request.Name, type);
        if (await _uow.Channels.CountAsync(c => c.TeamId == teamId, cancellationToken) >= MaxChannels)
        {
            throw new ConflictException($"A team can have at most {MaxChannels} channels.", "channel_limit");
        }

        if (request.CategoryId.HasValue)
        {
            _ = await _uow.Channels.GetCategoryAsync(teamId, request.CategoryId.Value, cancellationToken)
                ?? throw new NotFoundException("Category not found.");
        }

        var channel = new TeamChannel
        {
            TeamId = teamId,
            CategoryId = request.CategoryId,
            Name = name,
            Topic = NormalizeTopic(request.Topic),
            Type = type,
            Position = await _uow.Channels.NextChannelPositionAsync(teamId, request.CategoryId, cancellationToken),
            CreatedById = userId,
            CreatedAt = _clock.UtcNow
        };
        await _uow.Channels.AddAsync(channel, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyLayoutChangedAsync(teamId, cancellationToken);
        return CommunityMapper.ToDto(channel);
    }

    public async Task<ChannelDto> UpdateChannelAsync(string userId, int teamId, int channelId, UpdateChannelRequest request, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(userId, teamId, cancellationToken);
        var channel = await _uow.Channels.GetChannelAsync(teamId, channelId, cancellationToken)
            ?? throw new NotFoundException("Channel not found.");

        if (request.Name is not null)
        {
            channel.Name = NormalizeName(request.Name, channel.Type);
        }

        if (request.Topic is not null)
        {
            channel.Topic = NormalizeTopic(request.Topic);
        }

        if (request.ClearCategory == true)
        {
            channel.CategoryId = null;
        }
        else if (request.CategoryId.HasValue)
        {
            _ = await _uow.Channels.GetCategoryAsync(teamId, request.CategoryId.Value, cancellationToken)
                ?? throw new NotFoundException("Category not found.");
            channel.CategoryId = request.CategoryId;
        }

        if (request.Position.HasValue)
        {
            channel.Position = Math.Max(0, request.Position.Value);
        }

        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyLayoutChangedAsync(teamId, cancellationToken);
        return CommunityMapper.ToDto(channel);
    }

    public async Task DeleteChannelAsync(string userId, int teamId, int channelId, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureOwnerAsync(userId, teamId, cancellationToken);
        var channel = await _uow.Channels.GetChannelAsync(teamId, channelId, cancellationToken)
            ?? throw new NotFoundException("Channel not found.");

        if (channel.Type == ChannelType.Text &&
            await _uow.Channels.CountAsync(c => c.TeamId == teamId && c.Type == ChannelType.Text, cancellationToken) <= 1)
        {
            throw new ConflictException("A team needs at least one text channel.", "last_text_channel");
        }

        _uow.Channels.Remove(channel);
        await _uow.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyLayoutChangedAsync(teamId, cancellationToken);
    }

    public async Task<ChannelDto> EnsureVoiceChannelAccessAsync(string userId, int teamId, int channelId, CancellationToken cancellationToken = default)
    {
        await _guard.EnsureMemberAsync(userId, teamId, cancellationToken);
        var channel = await _uow.Channels.GetChannelAsync(teamId, channelId, cancellationToken)
            ?? throw new NotFoundException("Channel not found.");
        if (channel.Type != ChannelType.Voice)
        {
            throw new ValidationException("This is not a voice channel.", new { field = "channelId" });
        }

        return CommunityMapper.ToDto(channel);
    }

    private async Task<ChannelLayoutDto> BuildLayoutAsync(int teamId, bool isOwner, CancellationToken cancellationToken)
    {
        var categories = await _uow.Channels.GetCategoriesAsync(teamId, cancellationToken);
        var channels = await _uow.Channels.GetChannelsAsync(teamId, cancellationToken);
        var grouped = channels.Where(c => c.CategoryId.HasValue).ToLookup(c => c.CategoryId!.Value);

        var categoryDtos = categories
            .Select(c => new ChannelCategoryDto(c.CategoryId, teamId, c.Name, c.Position,
                grouped[c.CategoryId].Select(CommunityMapper.ToDto).ToList()))
            .ToList();
        var loose = channels.Where(c => !c.CategoryId.HasValue).Select(CommunityMapper.ToDto).ToList();
        return new ChannelLayoutDto(teamId, isOwner, categoryDtos, loose);
    }

    /// <summary>First visit to a team's community space seeds a sensible default layout.</summary>
    private async Task EnsureDefaultsAsync(Team team, CancellationToken cancellationToken)
    {
        var gate = SeedLocks.GetOrAdd(team.TeamId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (await _uow.Channels.AnyAsync(c => c.TeamId == team.TeamId, cancellationToken) ||
                await _uow.ChannelCategories.AnyAsync(c => c.TeamId == team.TeamId, cancellationToken))
            {
                return;
            }

            var now = _clock.UtcNow;
            var text = new ChannelCategory { TeamId = team.TeamId, Name = "Text Channels", Position = 0, CreatedAt = now };
            var voice = new ChannelCategory { TeamId = team.TeamId, Name = "Voice Channels", Position = 1, CreatedAt = now };
            await _uow.ChannelCategories.AddAsync(text, cancellationToken);
            await _uow.ChannelCategories.AddAsync(voice, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            TeamChannel Make(ChannelCategory category, string name, string? topic, ChannelType type, int position) => new()
            {
                TeamId = team.TeamId,
                CategoryId = category.CategoryId,
                Name = name,
                Topic = topic,
                Type = type,
                Position = position,
                CreatedById = team.OwnerId,
                CreatedAt = now
            };

            await _uow.Channels.AddRangeAsync(new[]
            {
                Make(text, "general", "Team-wide chat", ChannelType.Text, 0),
                Make(text, "study-help", "Ask questions and share resources", ChannelType.Text, 1),
                Make(voice, "Study Room", null, ChannelType.Voice, 0),
                Make(voice, "Lounge", null, ChannelType.Voice, 1)
            }, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private static ChannelType ParseType(string? value)
    {
        if (!Enum.TryParse<ChannelType>(value, true, out var type) || !Enum.IsDefined(type))
        {
            throw new ValidationException("Channel type must be Text or Voice.", new { field = "type" });
        }

        return type;
    }

    private static string NormalizeName(string? raw, ChannelType type)
    {
        var name = InputValidator.RequiredText(raw, "Channel name", 1, 60);
        if (type == ChannelType.Text)
        {
            name = Regex.Replace(name.ToLowerInvariant(), @"\s+", "-");
        }

        if (!NamePattern.IsMatch(name))
        {
            throw new ValidationException("Channel names can only contain letters, numbers, spaces, dashes and underscores.", new { field = "name" });
        }

        return name;
    }

    private static string? NormalizeTopic(string? topic)
    {
        var text = topic?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (text.Length > 250)
        {
            throw new ValidationException("Topic must be 250 characters or fewer.", new { field = "topic" });
        }

        return text;
    }
}

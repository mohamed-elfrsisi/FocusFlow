using System.Text.Json;

namespace FocusFlow.BLL.Services.Implementations.Ai;

public sealed class AiQuotaExceededException : Exception
{
    public AiQuotaExceededException()
        : base("The daily AI request limit has been reached.")
    {
    }
}

public sealed class AiAssistantService : IAiAssistantService
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly IAiService _ai;
    private readonly IAiQuotaService _quota;
    private readonly AiOptions _options;
    private readonly ILogger<AiAssistantService> _logger;

    public AiAssistantService(
        IAiService ai,
        IAiQuotaService quota,
        IOptions<AiOptions> options,
        ILogger<AiAssistantService> logger)
    {
        _ai = ai;
        _quota = quota;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<AiBreakdownDto?> BreakdownTaskAsync(string userId, AiBreakdownRequest request, CancellationToken cancellationToken = default)
    {
        ConsumeQuota(userId);

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return null;
        }

        var text = await _ai.AskAsync(AiPromptTemplates.BreakdownSystem, AiPromptTemplates.BuildBreakdown(request), cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var payload = TryDeserialize<BreakdownPayload>(text);
        if (payload?.Subtasks is null)
        {
            _logger.LogWarning("AI breakdown response could not be parsed.");
            return null;
        }

        var subtasks = new List<AiSubtaskDto>();
        foreach (var item in payload.Subtasks)
        {
            var title = (item.Title ?? string.Empty).Trim();
            if (title.Length == 0)
            {
                continue;
            }

            if (title.Length > 200)
            {
                title = title[..200].TrimEnd();
            }

            subtasks.Add(new AiSubtaskDto(title, Math.Clamp(item.Minutes, 5, 180)));
            if (subtasks.Count >= 6)
            {
                break;
            }
        }

        return subtasks.Count == 0 ? null : new AiBreakdownDto(subtasks, CleanNote(payload.Note));
    }

    public async Task<AiDayPlanDto?> PlanDayAsync(string userId, AiPlanRequest request, CancellationToken cancellationToken = default)
    {
        ConsumeQuota(userId);

        if (request.OpenTasks is null || request.OpenTasks.Count == 0)
        {
            return null;
        }

        var text = await _ai.AskAsync(AiPromptTemplates.PlanSystem, AiPromptTemplates.BuildPlan(request), cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var payload = TryDeserialize<PlanPayload>(text);
        if (payload?.Blocks is null)
        {
            _logger.LogWarning("AI day plan response could not be parsed.");
            return null;
        }

        var blocks = new List<AiPlanBlockDto>();
        foreach (var item in payload.Blocks)
        {
            var title = (item.Title ?? string.Empty).Trim();
            if (title.Length == 0)
            {
                continue;
            }

            blocks.Add(new AiPlanBlockDto(
                blocks.Count + 1,
                title,
                Math.Clamp(item.Minutes, 5, 240),
                (item.Why ?? string.Empty).Trim()));
            if (blocks.Count >= 6)
            {
                break;
            }
        }

        return blocks.Count == 0 ? null : new AiDayPlanDto(blocks, CleanNote(payload.Note));
    }

    public async Task<AiTextDto?> ExplainDashboardAsync(string userId, AiDashboardFactsRequest request, CancellationToken cancellationToken = default)
    {
        ConsumeQuota(userId);

        var text = await _ai.AskAsync(AiPromptTemplates.ExplainSystem, AiPromptTemplates.BuildExplain(request), cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return new AiTextDto(text.Trim());
    }

    public async Task<AiTextDto?> SummarizeTasksAsync(string userId, AiTaskSummaryRequest request, CancellationToken cancellationToken = default)
    {
        ConsumeQuota(userId);

        var text = await _ai.AskAsync(AiPromptTemplates.TaskSummarySystem, AiPromptTemplates.BuildTaskSummary(request), cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return new AiTextDto(text.Trim());
    }

    public async Task<AiTextDto?> SummarizeLibraryAsync(string userId, AiLibrarySummaryRequest request, CancellationToken cancellationToken = default)
    {
        ConsumeQuota(userId);

        var text = await _ai.AskAsync(AiPromptTemplates.LibrarySummarySystem, AiPromptTemplates.BuildLibrarySummary(request), cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return new AiTextDto(text.Trim());
    }

    private void ConsumeQuota(string userId)
    {
        if (!_quota.TryConsume(userId, _options.DailyQuotaPerUser, out _))
        {
            throw new AiQuotaExceededException();
        }
    }

    private static string? CleanNote(string? note)
    {
        var value = (note ?? string.Empty).Trim();
        return value.Length == 0 ? null : value;
    }

    private static T? TryDeserialize<T>(string text) where T : class
    {
        var json = ExtractJson(text);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ExtractJson(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var newline = trimmed.IndexOf('\n');
            if (newline >= 0)
            {
                trimmed = trimmed[(newline + 1)..];
            }

            var close = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (close >= 0)
            {
                trimmed = trimmed[..close];
            }
        }

        var start = trimmed.IndexOf('{');
        var end = trimmed.LastIndexOf('}');
        return start >= 0 && end > start ? trimmed[start..(end + 1)] : null;
    }

    private sealed class BreakdownPayload
    {
        public List<SubtaskPayload>? Subtasks { get; set; }
        public string? Note { get; set; }
    }

    private sealed class SubtaskPayload
    {
        public string? Title { get; set; }
        public int Minutes { get; set; }
    }

    private sealed class PlanPayload
    {
        public List<BlockPayload>? Blocks { get; set; }
        public string? Note { get; set; }
    }

    private sealed class BlockPayload
    {
        public int Order { get; set; }
        public string? Title { get; set; }
        public int Minutes { get; set; }
        public string? Why { get; set; }
    }
}

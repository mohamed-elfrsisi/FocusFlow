using System.Text.Json;
using System.Text.RegularExpressions;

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

    public async Task<AiSelfReportDto?> SelfReportAsync(string userId, AiSelfReportRequest request, CancellationToken cancellationToken = default)
    {
        BuildSelfReport(request, out var headline, out var status, out var wins, out var nextSteps, out var warning);

        var aiText = await TryEnrichAsync(AiPromptTemplates.SelfReportSystem, AiPromptTemplates.BuildSelfReport(request), cancellationToken);
        if (!string.IsNullOrWhiteSpace(aiText))
        {
            status = aiText;
        }

        return new AiSelfReportDto(headline, status, wins, nextSteps, warning);
    }

    public async Task<AiTeamCoachDto?> TeamCoachAsync(string userId, AiTeamCoachRequest request, CancellationToken cancellationToken = default)
    {
        var messages = request.Messages ?? Array.Empty<AiTeamMessageDto>();
        var summary = BuildTeamSummary(messages);
        var actionItems = BuildTeamActions(request.Self);
        var focusSuggestion = BuildFocusSuggestion(request.Self, request.AvailableMinutes);

        var aiText = await TryEnrichAsync(AiPromptTemplates.TeamCoachSystem, AiPromptTemplates.BuildTeamCoach(request), cancellationToken);
        if (!string.IsNullOrWhiteSpace(aiText))
        {
            summary = aiText;
        }

        return new AiTeamCoachDto(summary, actionItems, focusSuggestion);
    }

    public async Task<AiSpamReportDto?> SpamReportAsync(string userId, AiSpamReportRequest request, CancellationToken cancellationToken = default)
    {
        var messages = request.Messages ?? Array.Empty<AiSpamMessageDto>();
        var report = BuildSpamReport(messages);

        var aiText = await TryEnrichAsync(AiPromptTemplates.SpamReportSystem, AiPromptTemplates.BuildSpamReport(request), cancellationToken);
        if (!string.IsNullOrWhiteSpace(aiText))
        {
            report = report with { Summary = aiText };
        }

        return report;
    }

    private async Task<string?> TryEnrichAsync(string system, string user, CancellationToken cancellationToken)
    {
        try
        {
            var text = await _ai.AskAsync(system, user, cancellationToken);
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
        catch (AiQuotaExceededException)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI enrichment failed; using the built-in report.");
            return null;
        }
    }

    private static void BuildSelfReport(
        AiSelfReportRequest request,
        out string headline,
        out string status,
        out List<string> wins,
        out List<string> nextSteps,
        out string? warning)
    {
        wins = new List<string>();
        nextSteps = new List<string>();
        warning = null;

        if (request.DailyDone > 0)
        {
            wins.Add("Finished " + request.DailyDone + " " + Plural(request.DailyDone, "task") + " today.");
        }

        if (request.Streak >= 2)
        {
            wins.Add("You are on a " + request.Streak + "-day streak. Keep it alive.");
        }

        if (request.Last7 > request.Prev7)
        {
            wins.Add("You finished more in the last 7 days than the 7 before.");
        }

        if (request.LibraryCount > 0)
        {
            wins.Add("You have " + request.LibraryCount + " " + Plural(request.LibraryCount, "item") + " saved in your library.");
        }

        if (request.TeamCount > 0)
        {
            wins.Add("You study with " + request.TeamCount + " " + Plural(request.TeamCount, "team") + ".");
        }

        if (request.Overdue > 0)
        {
            nextSteps.Add("Clear " + request.Overdue + " overdue " + Plural(request.Overdue, "task") + ", oldest first.");
        }

        if (request.HighOpen > 0)
        {
            nextSteps.Add("Do the " + request.HighOpen + " high-priority " + Plural(request.HighOpen, "task") + " before anything else.");
        }

        if (request.DailyTarget > 0 && request.DailyDone < request.DailyTarget)
        {
            var left = request.DailyTarget - request.DailyDone;
            nextSteps.Add("Finish " + left + " more " + Plural(left, "task") + " to reach today's goal.");
        }

        if (request.OpenTasks == 0)
        {
            nextSteps.Add("Add your next task so tomorrow starts clear.");
        }

        if (request.LibraryCount == 0)
        {
            nextSteps.Add("Save one file to your library so notes are easy to find.");
        }

        if (nextSteps.Count == 0)
        {
            nextSteps.Add("Pick one small task and start a 25-minute focus block.");
        }

        if (request.Overdue >= 3 || (request.OnTimeRate is not null && request.OnTimeRate < 40))
        {
            warning = "Your overdue load is growing. Block 25 minutes now and clear the oldest task.";
        }

        if (request.Overdue > 0)
        {
            headline = "Let's catch up, not pile up.";
        }
        else if (request.Streak >= 3)
        {
            headline = "You are on a roll.";
        }
        else if (request.DailyDone > 0)
        {
            headline = "Good progress today.";
        }
        else
        {
            headline = "Let's make today count.";
        }

        status = "Right now you have " + request.OpenTasks + " open " + Plural(request.OpenTasks, "task") +
                 (request.Overdue > 0 ? ", " + request.Overdue + " overdue" : "") +
                 ". You finished " + request.DoneToday + " today and " + request.Last7 + " in the last 7 days" +
                 (request.WeeklyTarget > 0 ? " of a " + request.WeeklyTarget + "-task weekly goal" : "") + ".";
    }

    private static string BuildTeamSummary(IReadOnlyList<AiTeamMessageDto> messages)
    {
        if (messages.Count == 0)
        {
            return "No recent messages in this channel. Start the conversation with a short hello or a study plan.";
        }

        var people = messages.Select(message => message.SenderName).Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var top = messages.Where(message => !string.IsNullOrWhiteSpace(message.SenderName))
            .GroupBy(message => message.SenderName, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count())
            .FirstOrDefault();

        var summary = messages.Count + " recent " + Plural(messages.Count, "message") + " from " +
                      people.Count + " " + Plural(people.Count, "person") + " in this channel";
        if (top is not null)
        {
            summary += ". Most active: " + top.Key + " with " + top.Count() + " " + Plural(top.Count(), "message");
        }

        return summary + ".";
    }

    private static List<string> BuildTeamActions(AiSelfReportRequest? self)
    {
        var actions = new List<string>();
        if (self is null)
        {
            actions.Add("Share one update so your team knows what you are working on.");
            return actions;
        }

        if (self.Overdue > 0)
        {
            actions.Add("Post a quick update, then clear " + self.Overdue + " overdue " + Plural(self.Overdue, "task") + ".");
        }

        if (self.HighOpen > 0)
        {
            actions.Add("Ask the team for help with your " + self.HighOpen + " high-priority " + Plural(self.HighOpen, "task") + ".");
        }

        if (self.DailyTarget > 0 && self.DailyDone < self.DailyTarget)
        {
            actions.Add("Finish " + (self.DailyTarget - self.DailyDone) + " more " + Plural(self.DailyTarget - self.DailyDone, "task") + " to hit today's goal.");
        }

        if (actions.Count == 0)
        {
            actions.Add("Reply to the newest message and start a short focus session together.");
        }

        return actions;
    }

    private static string BuildFocusSuggestion(AiSelfReportRequest? self, int availableMinutes)
    {
        var minutes = availableMinutes is >= 5 and <= 480 ? availableMinutes : 25;

        if (self is not null && self.Overdue > 0)
        {
            return "Start with the oldest overdue task for " + minutes + " minutes, then review in the chat.";
        }

        if (self is not null && self.HighOpen > 0)
        {
            return "Block " + minutes + " minutes for your high-priority task before joining the conversation.";
        }

        return "Try a " + minutes + "-minute focus block, then share your progress with the team.";
    }

    private static AiSpamReportDto BuildSpamReport(IReadOnlyList<AiSpamMessageDto> messages)
    {
        var signals = new List<string>();
        var advice = new List<string>();

        if (messages.Count == 0)
        {
            return new AiSpamReportDto(false, "low", "No recent messages to review. Nothing looks like spam.",
                signals, new List<string> { "Keep your messages clear and spaced out." });
        }

        var linkMessages = messages.Count(message => Regex.IsMatch(message.Content ?? string.Empty, @"https?://|www\.", RegexOptions.IgnoreCase));
        if (linkMessages >= 3 || (linkMessages > 0 && linkMessages * 100 / messages.Count >= 50))
        {
            signals.Add("Links appear in " + linkMessages + " of " + messages.Count + " messages.");
            advice.Add("Share fewer links and explain why each one matters.");
        }

        var capsMessages = messages.Count(message =>
        {
            var text = message.Content ?? string.Empty;
            var letters = text.Count(char.IsLetter);
            return letters >= 8 && (double)text.Count(char.IsUpper) / letters > 0.6;
        });
        if (capsMessages >= 2)
        {
            signals.Add(capsMessages + " messages are mostly capitals.");
            advice.Add("Write in normal case so the message is easier to read.");
        }

        var repeats = messages.GroupBy(message => (message.Content ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Key.Length > 0 && group.Count() >= 3)
            .ToList();
        if (repeats.Count > 0)
        {
            signals.Add("The same message is sent " + repeats.Max(group => group.Count()) + " or more times.");
            advice.Add("Say it once, then wait for a reply.");
        }

        var repeatedRuns = messages.Count(message => Regex.IsMatch(message.Content ?? string.Empty, @"(\S)\1{6,}"));
        if (repeatedRuns > 0)
        {
            signals.Add(repeatedRuns + " messages contain long runs of repeated characters.");
            advice.Add("Avoid spammy fillers like repeated letters or symbols.");
        }

        var ordered = messages.OrderBy(message => message.CreatedAt).ToList();
        var rapid = false;
        for (var i = 0; i + 6 < ordered.Count; i += 1)
        {
            if ((ordered[i + 6].CreatedAt - ordered[i].CreatedAt).TotalSeconds <= 60)
            {
                rapid = true;
                break;
            }
        }
        if (rapid)
        {
            signals.Add("You sent 7 or more messages within one minute.");
            advice.Add("Slow down and group your thoughts into fewer messages.");
        }

        var risk = signals.Count >= 2 ? "high" : signals.Count == 1 ? "medium" : "low";
        var isSpamming = signals.Count >= 2;

        var summary = isSpamming
            ? "Your recent messages show " + signals.Count + " spam-like patterns. This is a warning, not a punishment."
            : signals.Count == 1
                ? "One small pattern could be read as spam. Keep messages calm and spaced out."
                : "Your recent messages look normal. No spam pattern found.";

        if (advice.Count == 0)
        {
            advice.Add("Keep messages short, kind and spaced out.");
        }

        return new AiSpamReportDto(isSpamming, risk, summary, signals, advice);
    }

    private static string Plural(int count, string word) => count == 1 ? word : word + "s";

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

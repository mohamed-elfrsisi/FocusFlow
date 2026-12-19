using System.Text.Json;
using System.Text.RegularExpressions;
using FocusFlow.BLL.Localization;

namespace FocusFlow.BLL.Services.Implementations.Ai;

public sealed class AiQuotaExceededException : Exception
{
    public AiQuotaExceededException()
        : base(CultureText.T(
            "The daily AI request limit has been reached.",
            "تم الوصول إلى الحد اليومي لطلبات الذكاء الاصطناعي."))
    {
    }
}

public sealed class AiAssistantService : IAiAssistantService
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private static readonly string[] AccusingPhrases = { "spam", "spammy", "spam-like", "مزعج", "سبام", "block", "mute", "حظر" };
    private static readonly string[] ClearingPhrases = { "no spam", "not spam", "nothing suspicious", "looks normal", "look normal", "seems normal", "طبيعي", "لا مشكلة", "ليس هناك" };
    private static readonly string[] NegatedPhrases = { "no spam", "not spam", "nothing looks like spam", "nothing like spam", "no signs of spam", "لا يوجد سبام", "لا يوجد مزعج" };

    private readonly IAiService _ai;
    private readonly IAiQuotaService _quota;
    private readonly AiOptions _options;
    private readonly SpamOptions _spam;
    private readonly ILogger<AiAssistantService> _logger;

    public AiAssistantService(
        IAiService ai,
        IAiQuotaService quota,
        IOptions<AiOptions> options,
        IOptions<CommunityOptions> community,
        ILogger<AiAssistantService> logger)
    {
        _ai = ai;
        _quota = quota;
        _options = options.Value;
        _spam = community.Value.Spam;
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
        var assessment = BuildSpamReport(messages.Select(m => (m.Content, m.CreatedAt)).ToList());
        if (messages.Count == 0)
        {
            return Reconcile(assessment, null);
        }

        var aiText = await TryEnrichAsync(AiPromptTemplates.SpamReportSystem, AiPromptTemplates.BuildSpamReport(request), cancellationToken);
        var aiReport = string.IsNullOrWhiteSpace(aiText) ? null : TryDeserialize<SpamReportPayload>(aiText);

        return Reconcile(assessment, aiReport);
    }

    public async Task<AiChannelSpamScanDto?> ScanChannelSpamAsync(string ownerId, IReadOnlyList<AiChannelSpamMessageDto> messages, CancellationToken cancellationToken = default)
    {
        // The caller (controller) must verify ownerId owns the team (ITeamAccessGuard.EnsureOwnerAsync) before calling.
        if (messages.Count == 0)
        {
            return new AiChannelSpamScanDto(
                CultureText.T("No recent messages in this channel.", "لا توجد رسائل حديثة في هذه القناة."),
                Array.Empty<AiSpammerDto>());
        }

        // 1) Rules per sender: reuse the same assessment as the personal spam report.
        var perUser = new Dictionary<string, (string Name, SpamAssessment Assessment, int Count)>();
        foreach (var group in messages.GroupBy(m => m.UserId))
        {
            var items = group.Select(m => (m.Content, m.CreatedAt)).ToList();
            var name = group.Select(m => m.SenderName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? string.Empty;
            perUser[group.Key] = (name, BuildSpamReport(items), items.Count);
        }

        // 2) AI second opinion on the whole channel (may only raise the level, never lower it).
        var aiText = await TryEnrichAsync(AiPromptTemplates.TeamSpamScanSystem, AiPromptTemplates.BuildTeamSpamScan(messages), cancellationToken);
        var aiScan = string.IsNullOrWhiteSpace(aiText) ? null : TryDeserialize<TeamSpamScanPayload>(aiText);

        var flagged = new List<AiSpammerDto>();
        foreach (var (userId, entry) in perUser)
        {
            var aiUser = aiScan?.Users?.FirstOrDefault(u => string.Equals(u.UserId, userId, StringComparison.Ordinal));
            var level = Math.Max(entry.Assessment.Level, VerdictLevel(aiUser?.Verdict));
            if (level == 0)
            {
                continue;
            }

            flagged.Add(new AiSpammerDto(userId, entry.Name, RiskName(level), entry.Count,
                entry.Assessment.Signals, string.IsNullOrWhiteSpace(aiUser?.Reason) ? null : aiUser!.Reason!.Trim()));
        }

        flagged = flagged.OrderByDescending(f => f.Risk == "high").ThenByDescending(f => f.MessageCount).ToList();

        var summary = flagged.Count == 0
            ? CultureText.T("No spam pattern found in this channel.", "لم يتم العثور على نمط مزعج في هذه القناة.")
            : CultureText.T(
                flagged.Count + " " + Plural(flagged.Count, "member") + " look like spammers in this channel. Review before muting.",
                "يبدو أن " + flagged.Count + " من الأعضاء يرسلون رسائل مزعجة في هذه القناة. راجع قبل الكتم.");

        return new AiChannelSpamScanDto(summary, flagged);
    }

    /// <summary>The rules set the floor, the model may raise it, and the wording always follows the final level.</summary>
    private static AiSpamReportDto Reconcile(SpamAssessment assessment, SpamReportPayload? ai)
    {
        var level = Math.Max(assessment.Level, VerdictLevel(ai?.Verdict));
        var signals = Merge(assessment.Signals, ai?.Signals);
        var advice = Merge(assessment.Advice, ai?.Advice);
        var aiSummary = ai?.Summary?.Trim();
        var fallback = level == assessment.Level ? assessment.Summary : SummaryFor(level, signals.Count);
        var summary = !string.IsNullOrEmpty(aiSummary) && SummaryFits(aiSummary, level) ? aiSummary : fallback;

        return new AiSpamReportDto(level > 0, RiskName(level), summary, signals, advice);
    }

    private static int VerdictLevel(string? verdict) => (verdict ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "spam" => 2,
        "suspicious" or "warning" or "medium" => 1,
        _ => 0
    };

    private static string RiskName(int level) => level >= 2 ? "high" : level == 1 ? "medium" : "low";

    private static string SummaryFor(int level, int signalCount) => level >= 2
        ? CultureText.T(
            "Your recent messages show " + signalCount + " spam-like patterns. This is a warning, not a punishment.",
            "تُظهر رسائلك الأخيرة " + signalCount + " أنماط تشبه الرسائل المزعجة. هذا تحذير وليس عقوبة.")
        : level == 1
            ? CultureText.T(
                "One small pattern could be read as spam. Keep messages calm and spaced out.",
                "نمط صغير قد يُفهم كرسائل مزعجة. حافظ على هدوء الرسائل وتباعدها.")
            : CultureText.T(
                "Your recent messages look normal. No spam pattern found.",
                "تبدو رسائلك الأخيرة طبيعية. لم يتم العثور على نمط مزعج.");

    private static bool SummaryFits(string summary, int level)
    {
        var text = summary.ToLowerInvariant();
        if (level > 0)
        {
            return !ClearingPhrases.Any(text.Contains);
        }

        foreach (var negated in NegatedPhrases)
        {
            text = text.Replace(negated, " ");
        }

        return !AccusingPhrases.Any(text.Contains);
    }

    private static List<string> Merge(IReadOnlyList<string>? first, IReadOnlyList<string>? second)
    {
        var merged = new List<string>();
        foreach (var item in (first ?? Array.Empty<string>()).Concat(second ?? Array.Empty<string>()))
        {
            var value = (item ?? string.Empty).Trim();
            if (value.Length > 0 && merged.Count < 5 && !merged.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                merged.Add(value);
            }
        }

        return merged;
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
            wins.Add(CultureText.T(
                "Finished " + request.DailyDone + " " + Plural(request.DailyDone, "task") + " today.",
                "أنجزت " + request.DailyDone + " من المهام اليوم."));
        }

        if (request.Streak >= 2)
        {
            wins.Add(CultureText.T(
                "You are on a " + request.Streak + "-day streak. Keep it alive.",
                "أنت على سلسلة إنجاز لمدة " + request.Streak + " يومًا. حافظ عليها."));
        }

        if (request.Last7 > request.Prev7)
        {
            wins.Add(CultureText.T(
                "You finished more in the last 7 days than the 7 before.",
                "أنجزت في آخر 7 أيام أكثر من السبعة التي قبلها."));
        }

        if (request.LibraryCount > 0)
        {
            wins.Add(CultureText.T(
                "You have " + request.LibraryCount + " " + Plural(request.LibraryCount, "item") + " saved in your library.",
                "لديك " + request.LibraryCount + " عنصرًا محفوظًا في مكتبتك."));
        }

        if (request.TeamCount > 0)
        {
            wins.Add(CultureText.T(
                "You study with " + request.TeamCount + " " + Plural(request.TeamCount, "team") + ".",
                "تدرس مع " + request.TeamCount + " فريق."));
        }

        if (request.Overdue > 0)
        {
            nextSteps.Add(CultureText.T(
                "Clear " + request.Overdue + " overdue " + Plural(request.Overdue, "task") + ", oldest first.",
                "أنجز " + request.Overdue + " مهمة متأخرة، الأقدم أولاً."));
        }

        if (request.HighOpen > 0)
        {
            nextSteps.Add(CultureText.T(
                "Do the " + request.HighOpen + " high-priority " + Plural(request.HighOpen, "task") + " before anything else.",
                "ابدأ بالمهام ذات الأولوية العالية وعددها " + request.HighOpen + " قبل أي شيء آخر."));
        }

        if (request.DailyTarget > 0 && request.DailyDone < request.DailyTarget)
        {
            var left = request.DailyTarget - request.DailyDone;
            nextSteps.Add(CultureText.T(
                "Finish " + left + " more " + Plural(left, "task") + " to reach today's goal.",
                "أكمل " + left + " مهمة إضافية للوصول إلى هدف اليوم."));
        }

        if (request.OpenTasks == 0)
        {
            nextSteps.Add(CultureText.T(
                "Add your next task so tomorrow starts clear.",
                "أضف مهمتك التالية لتبدأ غدًا بوضوح."));
        }

        if (request.LibraryCount == 0)
        {
            nextSteps.Add(CultureText.T(
                "Save one file to your library so notes are easy to find.",
                "احفظ ملفًا واحدًا في مكتبتك لتسهيل العثور على ملاحظاتك."));
        }

        if (nextSteps.Count == 0)
        {
            nextSteps.Add(CultureText.T(
                "Pick one small task and start a 25-minute focus block.",
                "اختر مهمة صغيرة وابدأ جلسة تركيز لمدة 25 دقيقة."));
        }

        if (request.Overdue >= 3 || (request.OnTimeRate is not null && request.OnTimeRate < 40))
        {
            warning = CultureText.T(
                "Your overdue load is growing. Block 25 minutes now and clear the oldest task.",
                "يتزايد تراكم المهام المتأخرة. خصص 25 دقيقة الآن وأنجز أقدم مهمة.");
        }

        if (request.Overdue > 0)
        {
            headline = CultureText.T("Let's catch up, not pile up.", "لنلحق بالركب بدلاً من التراكم.");
        }
        else if (request.Streak >= 3)
        {
            headline = CultureText.T("You are on a roll.", "أنت في تقدم ممتاز.");
        }
        else if (request.DailyDone > 0)
        {
            headline = CultureText.T("Good progress today.", "تقدم جيد اليوم.");
        }
        else
        {
            headline = CultureText.T("Let's make today count.", "لنجعل اليوم مميزًا.");
        }

        var englishStatus = "Right now you have " + request.OpenTasks + " open " + Plural(request.OpenTasks, "task") +
                 (request.Overdue > 0 ? ", " + request.Overdue + " overdue" : "") +
                 ". You finished " + request.DoneToday + " today and " + request.Last7 + " in the last 7 days" +
                 (request.WeeklyTarget > 0 ? " of a " + request.WeeklyTarget + "-task weekly goal" : "") + ".";
        var arabicStatus = "لديك الآن " + request.OpenTasks + " مهمة مفتوحة" +
                 (request.Overdue > 0 ? "، و" + request.Overdue + " متأخرة" : "") +
                 ". أنجزت " + request.DoneToday + " اليوم و" + request.Last7 + " في آخر 7 أيام" +
                 (request.WeeklyTarget > 0 ? " من هدف أسبوعي قدره " + request.WeeklyTarget + " مهمة" : "") + ".";
        status = CultureText.T(englishStatus, arabicStatus);
    }

    private static string BuildTeamSummary(IReadOnlyList<AiTeamMessageDto> messages)
    {
        if (messages.Count == 0)
        {
            return CultureText.T(
                "No recent messages in this channel. Start the conversation with a short hello or a study plan.",
                "لا توجد رسائل حديثة في هذه القناة. ابدأ المحادثة بتحية قصيرة أو خطة دراسة.");
        }

        var people = messages.Select(message => message.SenderName).Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var top = messages.Where(message => !string.IsNullOrWhiteSpace(message.SenderName))
            .GroupBy(message => message.SenderName, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count())
            .FirstOrDefault();

        var englishSummary = messages.Count + " recent " + Plural(messages.Count, "message") + " from " +
                      people.Count + " " + Plural(people.Count, "person") + " in this channel";
        var arabicSummary = messages.Count + " رسالة حديثة من " + people.Count + " شخصًا في هذه القناة";
        if (top is not null)
        {
            englishSummary += ". Most active: " + top.Key + " with " + top.Count() + " " + Plural(top.Count(), "message");
            arabicSummary += ". الأكثر نشاطًا: " + top.Key + " برسائل " + top.Count();
        }

        return CultureText.T(englishSummary + ".", arabicSummary + ".");
    }

    private static List<string> BuildTeamActions(AiSelfReportRequest? self)
    {
        var actions = new List<string>();
        if (self is null)
        {
            actions.Add(CultureText.T(
                "Share one update so your team knows what you are working on.",
                "شارك تحديثًا واحدًا ليعرف فريقك ما تعمل عليه."));
            return actions;
        }

        if (self.Overdue > 0)
        {
            actions.Add(CultureText.T(
                "Post a quick update, then clear " + self.Overdue + " overdue " + Plural(self.Overdue, "task") + ".",
                "انشر تحديثًا سريعًا، ثم أنجز " + self.Overdue + " مهمة متأخرة."));
        }

        if (self.HighOpen > 0)
        {
            actions.Add(CultureText.T(
                "Ask the team for help with your " + self.HighOpen + " high-priority " + Plural(self.HighOpen, "task") + ".",
                "اطلب من الفريق المساعدة في مهامك ذات الأولوية العالية وعددها " + self.HighOpen + "."));
        }

        if (self.DailyTarget > 0 && self.DailyDone < self.DailyTarget)
        {
            actions.Add(CultureText.T(
                "Finish " + (self.DailyTarget - self.DailyDone) + " more " + Plural(self.DailyTarget - self.DailyDone, "task") + " to hit today's goal.",
                "أكمل " + (self.DailyTarget - self.DailyDone) + " مهمة إضافية للوصول إلى هدف اليوم."));
        }

        if (actions.Count == 0)
        {
            actions.Add(CultureText.T(
                "Reply to the newest message and start a short focus session together.",
                "رد على أحدث رسالة وابدأ جلسة تركيز قصيرة معًا."));
        }

        return actions;
    }

    private static string BuildFocusSuggestion(AiSelfReportRequest? self, int availableMinutes)
    {
        var minutes = availableMinutes is >= 5 and <= 480 ? availableMinutes : 25;

        if (self is not null && self.Overdue > 0)
        {
            return CultureText.T(
                "Start with the oldest overdue task for " + minutes + " minutes, then review in the chat.",
                "ابدأ بأقدم مهمة متأخرة لمدة " + minutes + " دقيقة، ثم راجع في الدردشة.");
        }

        if (self is not null && self.HighOpen > 0)
        {
            return CultureText.T(
                "Block " + minutes + " minutes for your high-priority task before joining the conversation.",
                "خصص " + minutes + " دقيقة لمهمتك ذات الأولوية العالية قبل الانضمام إلى المحادثة.");
        }

        return CultureText.T(
            "Try a " + minutes + "-minute focus block, then share your progress with the team.",
            "جرّب جلسة تركيز لمدة " + minutes + " دقيقة، ثم شارك تقدمك مع الفريق.");
    }

    private SpamAssessment BuildSpamReport(IReadOnlyList<(string Content, DateTime CreatedAt)> messages)
    {
        var signals = new List<string>();
        var advice = new List<string>();

        if (messages.Count == 0)
        {
            return new SpamAssessment(0,
                CultureText.T("No recent messages to review. Nothing looks like spam.",
                    "لا توجد رسائل حديثة للمراجعة. لا يبدو شيء كرسائل مزعجة."),
                signals, new List<string>
                {
                    CultureText.T("Keep your messages clear and spaced out.",
                        "حافظ على وضوح رسائلك وتباعدها.")
                });
        }

        var linkMessages = messages.Count(message => Regex.IsMatch(message.Content ?? string.Empty, @"https?://|www\.", RegexOptions.IgnoreCase));
        if (linkMessages >= 3 || (linkMessages > 0 && linkMessages * 100 / messages.Count >= 50))
        {
            signals.Add(CultureText.T(
                "Links appear in " + linkMessages + " of " + messages.Count + " messages.",
                "تظهر الروابط في " + linkMessages + " من " + messages.Count + " رسالة."));
            advice.Add(CultureText.T(
                "Share fewer links and explain why each one matters.",
                "شارك روابط أقل واشرح سبب أهمية كل رابط."));
        }

        var capsMessages = messages.Count(message =>
        {
            var text = message.Content ?? string.Empty;
            var letters = text.Count(char.IsLetter);
            return letters >= 8 && (double)text.Count(char.IsUpper) / letters > 0.6;
        });
        if (capsMessages >= 2)
        {
            signals.Add(CultureText.T(
                capsMessages + " messages are mostly capitals.",
                capsMessages + " رسائل مكتوبة بأحرف كبيرة في معظمها."));
            advice.Add(CultureText.T(
                "Write in normal case so the message is easier to read.",
                "اكتب بالحالة العادية لتسهيل قراءة الرسالة."));
        }

        var repeats = messages.GroupBy(message => (message.Content ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Key.Length > 0 && group.Count() >= 3)
            .ToList();
        if (repeats.Count > 0)
        {
            signals.Add(CultureText.T(
                "The same message is sent " + repeats.Max(group => group.Count()) + " or more times.",
                "نفس الرسالة مُرسلة " + repeats.Max(group => group.Count()) + " مرة أو أكثر."));
            advice.Add(CultureText.T(
                "Say it once, then wait for a reply.",
                "قلها مرة واحدة ثم انتظر الرد."));
        }

        var repeatedRuns = messages.Count(message => Regex.IsMatch(message.Content ?? string.Empty, @"(\S)\1{6,}"));
        if (repeatedRuns > 0)
        {
            signals.Add(CultureText.T(
                repeatedRuns + " messages contain long runs of repeated characters.",
                repeatedRuns + " رسائل تحتوي على تكرار طويل للأحرف."));
            advice.Add(CultureText.T(
                "Avoid spammy fillers like repeated letters or symbols.",
                "تجنب الحشو المزعج مثل تكرار الأحرف أو الرموز."));
        }

        var profane = messages.Count(message => SpamText.ContainsProfanity(message.Content, _spam.ProfanityWords));
        if (profane > 0)
        {
            signals.Add(CultureText.T(
                profane + " of " + messages.Count + " messages contain profanity.",
                profane + " من " + messages.Count + " رسالة تحتوي على ألفاظ نابية."));
            advice.Add(CultureText.T(
                "Keep the chat respectful; profanity is blocked automatically.",
                "حافظ على احترام المحادثة؛ الألفاظ النابية تُحظر تلقائيًا."));
        }

        var gibberish = messages.Count(message => SpamText.LooksLikeGibberish(message.Content, _spam));
        if (gibberish > 0)
        {
            signals.Add(CultureText.T(
                gibberish + " of " + messages.Count + " messages read as gibberish.",
                gibberish + " من " + messages.Count + " رسالة تبدو بلا معنى."));
            advice.Add(CultureText.T(
                "Write real words so people can follow the conversation.",
                "اكتب كلمات حقيقية ليتمكن الآخرون من متابعة المحادثة."));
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
            signals.Add(CultureText.T(
                "You sent 7 or more messages within one minute.",
                "أرسلت 7 رسائل أو أكثر خلال دقيقة واحدة."));
            advice.Add(CultureText.T(
                "Slow down and group your thoughts into fewer messages.",
                "تمهّل واجمع أفكارك في رسائل أقل."));
        }

        var level = signals.Count >= 2 ? 2 : signals.Count == 1 ? 1 : 0;

        if (advice.Count == 0)
        {
            advice.Add(CultureText.T(
                "Keep messages short, kind and spaced out.",
                "حافظ على رسائل قصيرة ولطيفة ومتباعدة."));
        }

        return new SpamAssessment(level, SummaryFor(level, signals.Count), signals, advice);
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

    private sealed class TeamSpamScanPayload
    {
        public List<TeamSpamUserPayload>? Users { get; set; }
        public string? Summary { get; set; }
    }

    private sealed class TeamSpamUserPayload
    {
        public string? UserId { get; set; }
        public string? Verdict { get; set; }
        public string? Reason { get; set; }
    }

    private sealed class SpamReportPayload
    {
        public string? Verdict { get; set; }
        public string? Summary { get; set; }
        public List<string>? Signals { get; set; }
        public List<string>? Advice { get; set; }
    }

    private sealed record SpamAssessment(int Level, string Summary, List<string> Signals, List<string> Advice);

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

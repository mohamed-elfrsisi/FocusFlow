using System.Globalization;
using System.Text.Json;

namespace FocusFlow.BLL.Services.Implementations.Ai;

public static class AiPromptTemplates
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public const string BreakdownSystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. " +
        "Break the given task into small steps a student can do in one sitting. " +
        "Reply with JSON only, no prose, no markdown: {\"subtasks\":[{\"title\":\"...\",\"minutes\":25}],\"note\":\"...\"}. 3 to 6 subtasks, each a concrete action the student can do in one sitting, in the requested output language.";

    public const string PlanSystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. " +
        "Build a short ordered day plan from the open tasks and the available minutes. " +
        "Reply with JSON only, no prose, no markdown: {\"blocks\":[{\"order\":1,\"title\":\"...\",\"minutes\":25,\"why\":\"...\"}],\"note\":\"...\"}. The blocks must total no more than availableMinutes. Use only the tasks given. One short reason per block.";

    public const string ExplainSystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. " +
        "Explain the student's dashboard numbers in plain language. " +
        "Reply with 3 to 5 short sentences of plain language and one suggestion. Do not use headings, lists, markdown or arithmetic. Use only the numbers given; if something needed is missing, say it is missing instead of estimating.";

    public const string TaskSummarySystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. " +
        "Summarize the student's task list and suggest what to do next. " +
        "Reply with 3 to 5 short sentences of plain language followed by one or two concrete suggestions. Do not use headings, lists or markdown. Use only the tasks given. Treat a task list that is empty as empty; do not estimate missing data.";

    public const string LibrarySummarySystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent files, subjects, numbers or deadlines. " +
        "Summarize the student's library using only the file names, types, sizes and upload dates given. You cannot read file contents. " +
        "Reply with 3 to 5 short sentences of plain language followed by one or two concrete suggestions. Do not use headings, lists or markdown. Treat an empty library as empty; do not estimate missing data.";

    public const string SelfReportSystem =
        "You are a study coach inside a study app for university students. Be concrete, kind and brief. Never invent tasks, numbers or deadlines. " +
        "Write a short first-person progress report for the student from the facts given: current status, what is going well, what needs attention and what to do next. " +
        "Reply with 2 to 4 short sentences of plain language, no headings, lists or markdown. Use only the numbers given.";

    public const string TeamCoachSystem =
        "You are a team study coach inside a study app for university students. Be concrete and brief. Never invent messages, numbers or deadlines. " +
        "Read the recent team chat sample and the student's own study facts. Give a short summary of the conversation, then what the student personally should do next in the chat and on their tasks. " +
        "Reply with 3 to 5 short sentences of plain language, no headings, lists or markdown.";

    public const string SpamReportSystem =
        "You are a moderation assistant inside a study app for university students. Be fair, factual and brief. Never accuse without evidence from the given messages. " +
        "Review the student's own recent messages and reach one verdict: \"normal\", \"suspicious\" or \"spam\". " +
        "The verdict and the summary must agree: if the summary says the messages look like spam, the verdict must be \"spam\". " +
        "Reply with JSON only, no prose, no markdown: {\"verdict\":\"normal|suspicious|spam\",\"summary\":\"...\",\"signals\":[\"...\"],\"advice\":[\"...\"]}. " +
        "The summary is 2 to 4 short sentences of plain language. At most 3 short signals and 3 short pieces of advice, in the requested output language. Use only the messages given.";

    public static string BuildBreakdown(AiBreakdownRequest request)
        => JsonSerializer.Serialize(new
        {
            title = request.Title ?? string.Empty,
            priority = request.Priority ?? string.Empty,
            dueDate = FormatDate(request.DueDate)
        }, Json);

    public static string BuildPlan(AiPlanRequest request)
        => JsonSerializer.Serialize(new
        {
            availableMinutes = request.AvailableMinutes,
            openTasks = (request.OpenTasks ?? Array.Empty<AiPlanTaskDto>()).Select(task => new
            {
                title = task.Title ?? string.Empty,
                priority = task.Priority ?? string.Empty,
                dueDate = FormatDate(task.DueDate)
            })
        }, Json);

    public static string BuildExplain(AiDashboardFactsRequest request)
        => JsonSerializer.Serialize(new
        {
            dailyTarget = request.DailyTarget,
            dailyDone = request.DailyDone,
            weeklyTarget = request.WeeklyTarget,
            weeklyDone = request.WeeklyDone,
            openTasks = request.OpenTasks,
            overdue = request.Overdue,
            doneToday = request.DoneToday,
            streak = request.Streak,
            last7 = request.Last7,
            prev7 = request.Prev7,
            onTimeRate = request.OnTimeRate,
            libraryCount = request.LibraryCount,
            highOpen = request.HighOpen,
            mediumOpen = request.MediumOpen,
            lowOpen = request.LowOpen
        }, Json);

    public static string BuildTaskSummary(AiTaskSummaryRequest request)
    {
        var tasks = request.Tasks ?? Array.Empty<AiTaskSummaryItemDto>();
        const int cap = 60;
        return JsonSerializer.Serialize(new
        {
            totalTasks = tasks.Count,
            shownTasks = Math.Min(tasks.Count, cap),
            tasks = tasks.Take(cap).Select(task => new
            {
                title = task.Title ?? string.Empty,
                priority = task.Priority ?? string.Empty,
                dueDate = FormatDate(task.DueDate),
                isDone = task.IsDone
            })
        }, Json);
    }

    public static string BuildLibrarySummary(AiLibrarySummaryRequest request)
    {
        var items = request.Items ?? Array.Empty<AiLibrarySummaryItemDto>();
        const int cap = 100;
        return JsonSerializer.Serialize(new
        {
            totalItems = items.Count,
            shownItems = Math.Min(items.Count, cap),
            items = items.Take(cap).Select(item => new
            {
                name = item.Name ?? string.Empty,
                fileType = item.FileType ?? string.Empty,
                fileSize = item.FileSize,
                uploadedAt = item.UploadedAt.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            })
        }, Json);
    }

    private static string FormatDate(DateOnly date)
        => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string BuildSelfReport(AiSelfReportRequest request)
        => JsonSerializer.Serialize(new
        {
            dailyTarget = request.DailyTarget,
            dailyDone = request.DailyDone,
            weeklyTarget = request.WeeklyTarget,
            weeklyDone = request.WeeklyDone,
            openTasks = request.OpenTasks,
            overdue = request.Overdue,
            doneToday = request.DoneToday,
            streak = request.Streak,
            last7 = request.Last7,
            prev7 = request.Prev7,
            onTimeRate = request.OnTimeRate,
            libraryCount = request.LibraryCount,
            highOpen = request.HighOpen,
            mediumOpen = request.MediumOpen,
            lowOpen = request.LowOpen,
            teamCount = request.TeamCount,
            friendCount = request.FriendCount
        }, Json);

    public static string BuildTeamCoach(AiTeamCoachRequest request)
    {
        var messages = request.Messages ?? Array.Empty<AiTeamMessageDto>();
        const int cap = 40;
        return JsonSerializer.Serialize(new
        {
            availableMinutes = request.AvailableMinutes,
            totalMessages = messages.Count,
            shownMessages = Math.Min(messages.Count, cap),
            messages = messages.TakeLast(cap).Select(message => new
            {
                sender = message.SenderName ?? string.Empty,
                content = Truncate(message.Content, 240),
                at = message.CreatedAt.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            }),
            self = new
            {
                openTasks = request.Self?.OpenTasks ?? 0,
                overdue = request.Self?.Overdue ?? 0,
                streak = request.Self?.Streak ?? 0,
                last7 = request.Self?.Last7 ?? 0
            }
        }, Json);
    }

    public static string BuildSpamReport(AiSpamReportRequest request)
    {
        var messages = request.Messages ?? Array.Empty<AiSpamMessageDto>();
        const int cap = 40;
        return JsonSerializer.Serialize(new
        {
            totalMessages = messages.Count,
            shownMessages = Math.Min(messages.Count, cap),
            messages = messages.TakeLast(cap).Select(message => new
            {
                content = Truncate(message.Content, 160),
                at = message.CreatedAt.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            })
        }, Json);
    }

    private static string Truncate(string? value, int max)
    {
        var text = (value ?? string.Empty).Trim();
        return text.Length <= max ? text : text[..max];
    }
}

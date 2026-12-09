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
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. Output language is English. " +
        "Break the given task into small steps a student can do in one sitting. " +
        "Reply with JSON only, no prose, no markdown: {\"subtasks\":[{\"title\":\"...\",\"minutes\":25}],\"note\":\"...\"}. 3 to 6 subtasks, each a concrete action the student can do in one sitting, in the same language as the task title.";

    public const string PlanSystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. Output language is English. " +
        "Build a short ordered day plan from the open tasks and the available minutes. " +
        "Reply with JSON only, no prose, no markdown: {\"blocks\":[{\"order\":1,\"title\":\"...\",\"minutes\":25,\"why\":\"...\"}],\"note\":\"...\"}. The blocks must total no more than availableMinutes. Use only the tasks given. One short reason per block.";

    public const string ExplainSystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. Output language is English. " +
        "Explain the student's dashboard numbers in plain language. " +
        "Reply with 3 to 5 short sentences of plain English and one suggestion. Do not use headings, lists, markdown or arithmetic. Use only the numbers given; if something needed is missing, say it is missing instead of estimating.";

    public const string TaskSummarySystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent tasks, numbers or deadlines. Output language is English. " +
        "Summarize the student's task list and suggest what to do next. " +
        "Reply with 3 to 5 short sentences of plain English followed by one or two concrete suggestions. Do not use headings, lists or markdown. Use only the tasks given. Treat a task list that is empty as empty; do not estimate missing data.";

    public const string LibrarySummarySystem =
        "You are an assistant inside a study app for university students. Be concrete and brief. Never invent files, subjects, numbers or deadlines. Output language is English. " +
        "Summarize the student's library using only the file names, types, sizes and upload dates given. You cannot read file contents. " +
        "Reply with 3 to 5 short sentences of plain English followed by one or two concrete suggestions. Do not use headings, lists or markdown. Treat an empty library as empty; do not estimate missing data.";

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
}

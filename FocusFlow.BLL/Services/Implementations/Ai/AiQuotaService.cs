using System.Collections.Concurrent;

namespace FocusFlow.BLL.Services.Implementations.Ai;

public sealed class AiQuotaService : IAiQuotaService
{
    private readonly ConcurrentDictionary<string, (DateOnly Day, int Count)> _userUsage = new();
    private readonly ConcurrentDictionary<string, (DateOnly Day, int Count)> _modelUsage = new();
    private readonly IClock _clock;

    public AiQuotaService(IClock clock)
    {
        _clock = clock;
    }

    public bool TryConsume(string userId, int dailyLimit, out int remaining)
        => TryConsume(_userUsage, userId, dailyLimit, out remaining);

    public bool TryConsumeModel(string model, int dailyLimit, out int remaining)
        => TryConsume(_modelUsage, model, dailyLimit, out remaining);

    private bool TryConsume(ConcurrentDictionary<string, (DateOnly Day, int Count)> usage, string key, int dailyLimit, out int remaining)
    {
        remaining = 0;
        if (dailyLimit <= 0)
        {
            return false;
        }

        var today = DateOnly.FromDateTime(_clock.UtcNow);
        while (true)
        {
            if (usage.TryGetValue(key, out var current))
            {
                var count = current.Day == today ? current.Count : 0;
                if (count >= dailyLimit)
                {
                    remaining = 0;
                    return false;
                }

                var updated = (today, count + 1);
                if (usage.TryUpdate(key, updated, current))
                {
                    remaining = dailyLimit - updated.Item2;
                    return true;
                }
            }
            else
            {
                var created = (today, 1);
                if (usage.TryAdd(key, created))
                {
                    remaining = dailyLimit - 1;
                    return true;
                }
            }
        }
    }
}

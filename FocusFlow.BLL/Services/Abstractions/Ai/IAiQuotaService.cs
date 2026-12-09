namespace FocusFlow.BLL.Services.Abstractions.Ai;

public interface IAiQuotaService
{
    bool TryConsume(string userId, int dailyLimit, out int remaining);
    bool TryConsumeModel(string model, int dailyLimit, out int remaining);
}

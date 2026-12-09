namespace FocusFlow.BLL.Services.Abstractions.Platform;

public interface IClock
{
    DateTime UtcNow { get; }
}

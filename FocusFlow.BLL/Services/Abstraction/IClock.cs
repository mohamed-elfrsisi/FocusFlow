namespace FocusFlow.BLL.Services.Abstraction;

public interface IClock
{
    DateTime UtcNow { get; }
}

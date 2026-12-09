using System.Text;

namespace FocusFlow.BLL.Services.Implementations.Platform;

public class Clock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

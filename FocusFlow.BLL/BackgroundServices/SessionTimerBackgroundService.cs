
namespace FocusFlow.BLL.BackgroundServices;

public class SessionTimerBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory ScopeFactory;
    private readonly ILogger<SessionTimerBackgroundService> Logger;

    /// <summary>
    /// Initializes the background service with its required dependencies.
    /// </summary>
    public SessionTimerBackgroundService(IServiceScopeFactory scopeFactory,ILogger<SessionTimerBackgroundService> logger)
    {
        ScopeFactory = scopeFactory;
        Logger = logger;
    }

    /// <summary>
    /// Executes the background timer loop until the application shuts down.
    /// </summary>
    /// <param name="stoppingToken">
    /// Signals when the application is shutting down.
    /// </param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // return false if timer has been stopped
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
                using var scope = ScopeFactory.CreateScope();
                var sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();

                await sessions.AdvanceActiveTimersAsync(stoppingToken);
            }
            // Handle cancellation when the application is shutting down.
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Stop the background loop.
                break;
            }
            // Handle unexpected errors without terminating the service.
            catch (System.Exception ex)
            {
                // Log the error that occurred during the current timer tick.
                Logger.LogError(
                    ex,
                    "Timer background tick failed :(");
            }
        }
    }
}

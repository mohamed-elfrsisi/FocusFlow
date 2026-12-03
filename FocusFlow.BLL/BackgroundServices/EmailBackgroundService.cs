
namespace FocusFlow.BLL.BackgroundServices;

public class EmailBackgroundService : BackgroundService
{
    private readonly IEmailQueue Queue;
    private readonly IServiceScopeFactory ScopeFactory;

    // Used to log errors when sending emails failed
    private readonly ILogger<EmailBackgroundService> Logger;

    public EmailBackgroundService(IEmailQueue queue,IServiceScopeFactory scopeFactory,ILogger<EmailBackgroundService> logger)
    {
        Queue = queue;
        ScopeFactory = scopeFactory;
        Logger = logger;
    }

    /// <summary>
    /// read email jobs from queue
    /// and processes them until the application stop
    /// </summary>
    /// <param name="stoppingToken">
    /// Signals when the application stop
    /// </param>
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await foreach (var job in Queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = ScopeFactory.CreateScope();
                var email = scope.ServiceProvider.GetRequiredService<IEmailService>();
                await email.SendAsync(
                    new EmailMessage(job.To,job.Subject,job.HtmlBody),stoppingToken);
            }
            // Handle cancellation when the application stop
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {

                break;
            }
            catch (System.Exception ex)
            {
                Logger.LogError(
                    ex,"Failed to send email to {Recipient}",job.To);
            }
        }
    }
}

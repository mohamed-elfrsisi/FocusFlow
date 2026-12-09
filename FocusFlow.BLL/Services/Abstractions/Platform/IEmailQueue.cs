namespace FocusFlow.BLL.Services.Abstractions.Platform;

public interface IEmailQueue
{
    bool Enqueue(EmailJob job);
    IAsyncEnumerable<EmailJob> ReadAllAsync(CancellationToken cancellationToken);
}

namespace FocusFlow.BLL.Services.Abstraction;

public interface IEmailQueue
{
    bool Enqueue(EmailJob job);
    IAsyncEnumerable<EmailJob> ReadAllAsync(CancellationToken cancellationToken);
}

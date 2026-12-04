namespace FocusFlow.BLL.Services.Abstraction;

public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

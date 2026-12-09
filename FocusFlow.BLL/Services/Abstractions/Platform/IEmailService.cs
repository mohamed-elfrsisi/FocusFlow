namespace FocusFlow.BLL.Services.Abstractions.Platform;

public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

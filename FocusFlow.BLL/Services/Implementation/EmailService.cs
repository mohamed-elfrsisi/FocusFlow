using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace FocusFlow.BLL.Services.Implementation;

public class EmailService : IEmailService
{
    private const string LogoResourceName = "FocusFlow.BLL.Assets.favicon-128x128.png";

    private readonly SmtpOptions _smtp;
    private readonly FileStorageOptions _storage;
    private readonly ILogger<EmailService> Logger;

    public EmailService(IOptions<SmtpOptions> smtp, IOptions<FileStorageOptions> storage, ILogger<EmailService> logger)
    {
        _smtp = smtp.Value;
        _storage = storage.Value;
        Logger = logger;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_smtp.Host))
            {
                await WriteToDevOutboxAsync(message, cancellationToken);
                return;
            }

            var mime = new MimeMessage();
            mime.From.Add(MailboxAddress.Parse(string.IsNullOrWhiteSpace(_smtp.From) ? "no-reply@focusflow.local" : _smtp.From));
            mime.To.Add(MailboxAddress.Parse(message.To));
            mime.Subject = message.Subject;

            var builder = new BodyBuilder { HtmlBody = message.HtmlBody };
            using (var logoStream = typeof(EmailService).Assembly.GetManifestResourceStream(LogoResourceName))
            {
                if (logoStream is not null)
                {
                    var logo = builder.LinkedResources.Add("focusflow-logo.png", logoStream);
                    logo.ContentId = EmailTemplates.LogoContentId;
                }

                mime.Body = builder.ToMessageBody();
            }

            using var client = new SmtpClient();
            await client.ConnectAsync(_smtp.Host, _smtp.Port,
                _smtp.UseStartTls ? SecureSocketOptions.StartTlsWhenAvailable : SecureSocketOptions.Auto,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(_smtp.User))
            {
                await client.AuthenticateAsync(_smtp.User, _smtp.Password, cancellationToken);
            }

            await client.SendAsync(mime, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
            Logger.LogInformation("Sent email to {Recipient} with subject {Subject}", message.To, message.Subject);
        }
        catch (FocusFlow.BLL.Exception.AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private async Task WriteToDevOutboxAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var directory = Path.Combine(_storage.RootPath, "dev-emails");
        Directory.CreateDirectory(directory);
        var safeSubject = string.Concat(message.Subject.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
        var file = Path.Combine(directory, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{safeSubject}-{Guid.NewGuid():N}.html");
        await File.WriteAllTextAsync(file, InlineLogo(message.HtmlBody), cancellationToken);
        Logger.LogWarning("SMTP is not configured. Development email for {Recipient} written to {File}", message.To, file);
    }

    private static string InlineLogo(string html)
    {
        using var logoStream = typeof(EmailService).Assembly.GetManifestResourceStream(LogoResourceName);
        if (logoStream is null)
        {
            return html;
        }

        using var buffer = new MemoryStream();
        logoStream.CopyTo(buffer);
        var dataUri = "data:image/png;base64," + Convert.ToBase64String(buffer.ToArray());
        return html.Replace($"cid:{EmailTemplates.LogoContentId}", dataUri, StringComparison.Ordinal);
    }
}

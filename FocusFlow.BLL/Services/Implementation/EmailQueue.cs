using System.Threading.Channels;

namespace FocusFlow.BLL.Services.Implementation;

public sealed class EmailQueue : IEmailQueue
{
    private readonly Channel<EmailJob> _channel = Channel.CreateBounded<EmailJob>(
        new BoundedChannelOptions(200)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false
        });

    /// <summary>
    /// Adds an email job to the queue without waiting for it to be sent.
    /// </summary>
    public bool Enqueue(EmailJob job)
    {
        try
        {
            return _channel.Writer.TryWrite(job);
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

    /// <summary>
    /// Reads email jobs from the queue one by one until it is stopped.
    /// </summary>
    public IAsyncEnumerable<EmailJob> ReadAllAsync(CancellationToken cancellationToken)
    {
        try
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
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
}

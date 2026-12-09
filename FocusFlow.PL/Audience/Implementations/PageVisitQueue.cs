using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.Implementations;

public sealed class PageVisitQueue : IPageVisitQueue
{
    private readonly Channel<PageVisitRecord> _channel = Channel.CreateBounded<PageVisitRecord>(
        new BoundedChannelOptions(2048)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    public bool TryEnqueue(PageVisitRecord record) => _channel.Writer.TryWrite(record);

    public IAsyncEnumerable<PageVisitRecord> ReadAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}

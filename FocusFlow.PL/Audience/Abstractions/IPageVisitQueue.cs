using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace FocusFlow.PL.Audience.Abstractions;

public interface IPageVisitQueue
{
    bool TryEnqueue(PageVisitRecord record);
    IAsyncEnumerable<PageVisitRecord> ReadAllAsync(CancellationToken cancellationToken);
}

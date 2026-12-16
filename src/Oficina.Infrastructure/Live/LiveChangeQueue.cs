using System.Threading.Channels;

namespace Oficina.Infrastructure.Live;

public sealed class LiveChangeQueue
{
    private readonly Channel<string[]> _changes = Channel.CreateBounded<string[]>(
        new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Add(IReadOnlyCollection<string> areas)
    {
        if (areas.Count > 0)
            _changes.Writer.TryWrite([.. areas.Order(StringComparer.Ordinal)]);
    }

    public IAsyncEnumerable<string[]> ReadAllAsync(CancellationToken ct) => _changes.Reader.ReadAllAsync(ct);
}

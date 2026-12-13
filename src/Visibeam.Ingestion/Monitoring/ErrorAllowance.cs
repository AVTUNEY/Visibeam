using System.Collections.Concurrent;

namespace Visibeam.Ingestion.Monitoring;

public sealed class ErrorAllowance(CollectionOptions options, TimeProvider clock)
{
    private readonly ConcurrentDictionary<Guid, (long Minute, int Count)> _sites = new();

    public bool TryTake(Guid siteId)
    {
        var minute = clock.GetUtcNow().ToUnixTimeSeconds() / 60;
        var taken = _sites.AddOrUpdate(
            siteId,
            static (_, now) => (now, 1),
            static (_, used, now) => used.Minute == now ? (now, used.Count < int.MaxValue ? used.Count + 1 : used.Count) : (now, 1),
            minute);
        return taken.Count <= options.ErrorsPerMinute;
    }
}

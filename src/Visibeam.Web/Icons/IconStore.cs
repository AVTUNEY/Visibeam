using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;

namespace Visibeam.Web.Icons;

public sealed class IconStore : IDisposable
{
    private const long MostBytes = 32 * 1024 * 1024;
    private const int EntryOverhead = 256;
    private const int FetchesAtOnce = 4;

    private static readonly TimeSpan _keepFound = TimeSpan.FromDays(1);
    private static readonly TimeSpan _keepMissing = TimeSpan.FromHours(1);

    private readonly MemoryCache _known = new(new MemoryCacheOptions { SizeLimit = MostBytes });
    private readonly ConcurrentDictionary<string, Lazy<Task<IconImage?>>> _running = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _places = new(FetchesAtOnce);
    private readonly IconFetcher _fetcher;
    private readonly IconOptions _options;

    public IconStore(IconOptions options)
        : this(options, GuardedConnections.Standard.CreateHandler())
    {
    }

    internal IconStore(IconOptions options, HttpMessageHandler handler)
    {
        _options = options;
        _fetcher = new(handler);
    }

    public bool IsKnown(string domain) => _known.TryGetValue<IconImage?>(domain, out var icon) && icon is not null;

    public async Task<IconImage?> FindAsync(string domain, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return null;
        }

        return _known.TryGetValue<IconImage?>(domain, out var icon)
            ? icon
            : await _running.GetOrAdd(domain, key => new(() => FetchAsync(key))).Value.WaitAsync(cancellationToken);
    }

    public void Dispose()
    {
        _fetcher.Dispose();
        _known.Dispose();
        _places.Dispose();
    }

    private async Task<IconImage?> FetchAsync(string domain)
    {
        await _places.WaitAsync();
        try
        {
            var icon = await _fetcher.FindAsync(domain);
            _known.Set(domain, icon, new MemoryCacheEntryOptions
            {
                Size = EntryOverhead + (icon?.Content.Length ?? 0),
                AbsoluteExpirationRelativeToNow = icon is null ? _keepMissing : _keepFound,
            });
            return icon;
        }
        finally
        {
            _running.TryRemove(domain, out _);
            _places.Release();
        }
    }
}

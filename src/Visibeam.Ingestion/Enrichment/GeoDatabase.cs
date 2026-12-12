using System.Net;
using MaxMind.Db;

namespace Visibeam.Ingestion.Enrichment;

public sealed class GeoDatabase : IPlaceFinder, IDisposable
{
    private const string EnglishName = "en";

    private readonly Reader? _reader;

    public GeoDatabase(string? path)
    {
        _reader = path is { Length: > 0 } && File.Exists(path) ? new Reader(path, FileAccessMode.MemoryMapped) : null;
    }

    public bool IsAvailable => _reader is not null;

    public Place Find(IPAddress address)
    {
        if (_reader?.Find<Dictionary<string, object>>(address) is not { } record)
        {
            return Place.Unknown;
        }

        var country = Text(Map(record, "country"), "iso_code") ?? Text(Map(record, "registered_country"), "iso_code");
        var region = record.GetValueOrDefault("subdivisions") is List<object> { Count: > 0 } subdivisions
            ? Text(subdivisions[0] as Dictionary<string, object>, "iso_code")
            : null;
        var city = Text(Map(Map(record, "city"), "names"), EnglishName);
        return new(country, country is null || region is null ? null : $"{country}-{region}", city);
    }

    public void Dispose() => _reader?.Dispose();

    private static Dictionary<string, object>? Map(Dictionary<string, object>? source, string key) =>
        source?.GetValueOrDefault(key) as Dictionary<string, object>;

    private static string? Text(Dictionary<string, object>? source, string key) => source?.GetValueOrDefault(key) as string;
}

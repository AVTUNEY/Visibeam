namespace Visibeam.Conformance.Products;

public sealed record SessionRecord
{
    public long Visits { get; init; }

    public long Views { get; init; }

    public long Events { get; init; }

    public DateTimeOffset First { get; init; }

    public DateTimeOffset Last { get; init; }

    public long Seconds { get; init; }

    public long Activity { get; init; }

    public string? Identity { get; init; }

    public string? Browser { get; init; }

    public string? Country { get; init; }

    public string? Referrer { get; init; }

    public IReadOnlyDictionary<string, string> Properties { get; init; } = new Dictionary<string, string>();
}

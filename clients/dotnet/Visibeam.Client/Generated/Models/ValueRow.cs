namespace Visibeam.Client;

public sealed record ValueRow
{
    public required IReadOnlyList<NamedValue> Values { get; init; }

    public required string? Country { get; init; }

    public required HeadlineNumbers Numbers { get; init; }
}

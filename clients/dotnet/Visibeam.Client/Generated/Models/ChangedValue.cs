namespace Visibeam.Client;

public sealed record ChangedValue
{
    public required IReadOnlyList<NamedValue> Values { get; init; }

    public required string? Country { get; init; }

    public required HeadlineNumbers Now { get; init; }

    public required HeadlineNumbers Before { get; init; }
}

namespace Visibeam.Client;

public sealed record NamedValueList
{
    public required IReadOnlyList<NamedValue> Items { get; init; }
}

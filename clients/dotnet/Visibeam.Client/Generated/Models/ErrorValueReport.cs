namespace Visibeam.Client;

public sealed record ErrorValueReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<ErrorValue> Items { get; init; }
}

namespace Visibeam.Client;

public sealed record RevenueValueReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<RevenueValue> Items { get; init; }
}

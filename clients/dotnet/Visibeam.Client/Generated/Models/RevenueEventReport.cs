namespace Visibeam.Client;

public sealed record RevenueEventReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<RevenueEventRow> Items { get; init; }
}

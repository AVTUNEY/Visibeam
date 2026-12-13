namespace Visibeam.Client;

public sealed record RevenueEventRow
{
    public required string Name { get; init; }

    public required decimal Amount { get; init; }

    public required long Orders { get; init; }
}

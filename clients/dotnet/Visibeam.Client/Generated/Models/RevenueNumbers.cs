namespace Visibeam.Client;

public sealed record RevenueNumbers
{
    public required decimal Amount { get; init; }

    public required long Orders { get; init; }

    public required long Buyers { get; init; }

    public required long Visitors { get; init; }

    public required decimal? AverageOrder { get; init; }

    public required decimal? PerVisitor { get; init; }
}

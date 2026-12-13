namespace Visibeam.Client;

public sealed record RevenueValue
{
    public required NamedValue Value { get; init; }

    public required string? Country { get; init; }

    public required decimal Amount { get; init; }

    public required long Orders { get; init; }

    public required long Buyers { get; init; }
}

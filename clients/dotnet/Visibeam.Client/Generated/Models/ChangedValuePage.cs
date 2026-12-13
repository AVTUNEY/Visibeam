namespace Visibeam.Client;

public sealed record ChangedValuePage : IPage<ChangedValue>
{
    public required Period Period { get; init; }

    public required Period? ComparedPeriod { get; init; }

    public required IReadOnlyList<ChangedValue> Items { get; init; }

    public required long Total { get; init; }

    public required int Page { get; init; }

    public required int Limit { get; init; }
}

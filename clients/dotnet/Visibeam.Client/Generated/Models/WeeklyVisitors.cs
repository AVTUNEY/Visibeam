namespace Visibeam.Client;

public sealed record WeeklyVisitors
{
    public required string Day { get; init; }

    public required int Hour { get; init; }

    public required long Visitors { get; init; }
}

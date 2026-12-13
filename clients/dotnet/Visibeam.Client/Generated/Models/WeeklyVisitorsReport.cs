namespace Visibeam.Client;

public sealed record WeeklyVisitorsReport
{
    public required Period Period { get; init; }

    public required IReadOnlyList<WeeklyVisitors> Items { get; init; }
}

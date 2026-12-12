using Visibeam.Analytics.Values;

namespace Visibeam.Analytics.Breakdown;

public sealed record BreakdownRequest(ValueSelection Values)
{
    public BreakdownColumn Column { get; init; }

    public int Field { get; init; }

    public bool IsAscending { get; init; }
}

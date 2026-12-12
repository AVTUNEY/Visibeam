using Visibeam.Analytics.Sessions;
using Visibeam.Analytics.Weekly;

namespace Visibeam.Web.Features.Sessions;

public sealed record SessionsData
{
    public SessionTotals? Totals { get; init; }

    public SessionTotals? TotalsBefore { get; init; }

    public SessionPage? List { get; init; }

    public int Page { get; init; } = 1;

    public IReadOnlyList<WeeklyHour>? Weekly { get; init; }
}

using Visibeam.Analytics.Revenue;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Revenue;

public sealed record RevenueData
{
    public IReadOnlyList<RevenueCurrency>? Currencies { get; init; }

    public string? Currency { get; init; }

    public RevenueTotals? Totals { get; init; }

    public RevenueTotals? TotalsBefore { get; init; }

    public IReadOnlyList<RevenuePoint>? Series { get; init; }

    public IReadOnlyList<RevenuePoint>? SeriesBefore { get; init; }

    public IReadOnlyList<RevenueEvent>? Events { get; init; }

    public Dictionary<FilterField, IReadOnlyList<RevenueRow>?> Lists { get; init; } = [];

    public RevenueBuyers? Buyers { get; init; }
}

using Visibeam.Analytics.Revenue;

namespace Visibeam.Web.Api.Contracts;

internal sealed record RevenueNumbers(decimal Amount, long Orders, long Buyers, long Visitors, decimal? AverageOrder, decimal? PerVisitor)
{
    public static RevenueNumbers Of(RevenueTotals totals) => new(totals.Sum, totals.Orders, totals.Buyers, totals.Visitors, totals.Average, totals.PerVisitor);
}

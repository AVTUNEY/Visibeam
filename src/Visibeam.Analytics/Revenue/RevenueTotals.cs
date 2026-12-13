using System.Text.Json.Serialization;

namespace Visibeam.Analytics.Revenue;

public sealed record RevenueTotals(decimal Sum, long Orders, long Buyers, long Visitors)
{
    [JsonIgnore]
    public decimal? Average => Orders == 0 ? null : Sum / Orders;

    [JsonIgnore]
    public decimal? PerVisitor => Visitors == 0 ? null : Sum / Visitors;
}

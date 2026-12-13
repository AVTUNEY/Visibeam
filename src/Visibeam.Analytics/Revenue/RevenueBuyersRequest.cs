using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;

namespace Visibeam.Analytics.Revenue;

public sealed record RevenueBuyersRequest(RevenueRequest Revenue, PageRequest Page)
{
    public SessionSearch? Search { get; init; }

    public RevenueOrder Order { get; init; }

    public bool IsAscending { get; init; }
}

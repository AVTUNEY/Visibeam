using Visibeam.Analytics.Activity;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public sealed record ReportState<TData>(
    string Url, DateTimeOffset LoadedAt, DateRange Range, DateRange? ComparedRange, BucketUnit Unit, SiteActivity? Activity, TData? Data)
    where TData : class
{
    public bool IsWaiting => Activity is { FirstEventAt: null };
}

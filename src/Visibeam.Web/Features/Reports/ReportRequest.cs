using Visibeam.Analytics.Activity;
using Visibeam.Domain.Reporting;

namespace Visibeam.Web.Features.Reports;

public sealed record ReportRequest(
    SiteContext Context, ReportAddress Address, DateTimeOffset Now, SiteActivity? Activity, ReportScope Scope, ReportScope? Before, BucketUnit Unit)
{
    public bool IsWaiting => Activity is { FirstEventAt: null };
}

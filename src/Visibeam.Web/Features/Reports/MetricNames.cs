using Visibeam.Domain.Reporting;
using Visibeam.Domain.Sites;

namespace Visibeam.Web.Features.Reports;

public static class MetricNames
{
    public static string Of(HeadlineMetric metric, SiteKind site) => metric == HeadlineMetric.Views ? Views(site) : metric.ToString();

    public static string Views(SiteKind site) => site switch
    {
        SiteKind.Link => "Clicks",
        SiteKind.Pixel => "Openings",
        _ => nameof(HeadlineMetric.Views),
    };
}

using Visibeam.Analytics.Headline;

namespace Visibeam.Web.Api.Contracts;

internal sealed record HeadlineNumbers(long Visitors, long Visits, long Views, long Bounces, double? BounceRate, double? VisitSeconds, double? ViewsPerVisit)
{
    public static HeadlineNumbers Of(HeadlineResult result) => new(
        result.Visitors, result.Visits, result.Views, result.Bounces, result.BounceRate, result.AverageVisitSeconds, result.ViewsPerVisit);
}

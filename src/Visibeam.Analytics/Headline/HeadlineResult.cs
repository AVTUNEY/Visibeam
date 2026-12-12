namespace Visibeam.Analytics.Headline;

public sealed record HeadlineResult(long Visitors, long Visits, long Views, long Bounces, long TotalSeconds)
{
    public double? BounceRate => Visits == 0 ? null : (double)Bounces / Visits;

    public double? AverageVisitSeconds => Visits == 0 ? null : (double)TotalSeconds / Visits;

    public double? ViewsPerVisit => Visits == 0 ? null : (double)Views / Visits;
}

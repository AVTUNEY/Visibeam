using System.Text.Json.Serialization;

namespace Visibeam.Analytics.Headline;

public sealed record HeadlineResult(long Visitors, long Visits, long Views, long Bounces, long TotalSeconds)
{
    [JsonIgnore]
    public double? BounceRate => Visits == 0 ? null : (double)Bounces / Visits;

    [JsonIgnore]
    public double? AverageVisitSeconds => Visits == 0 ? null : (double)TotalSeconds / Visits;

    [JsonIgnore]
    public double? ViewsPerVisit => Visits == 0 ? null : (double)Views / Visits;
}

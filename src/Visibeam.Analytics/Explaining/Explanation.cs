using System.Text.Json.Serialization;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Explaining;

public sealed record Explanation(HeadlineMetric Metric, long Now, long Before, double NormalVariation, IReadOnlyList<Cause> Causes)
{
    [JsonIgnore]
    public long Difference => Now - Before;

    [JsonIgnore]
    public bool HasMoved => Difference != 0 && Math.Abs(Difference) >= NormalVariation;
}

using System.Text.Json.Serialization;

namespace Visibeam.Analytics.Goals;

public sealed record GoalResult(long Visitors, long Converted, long Completions, long? MedianSeconds)
{
    [JsonIgnore]
    public double? Rate => Visitors == 0 ? null : (double)Converted / Visitors;
}

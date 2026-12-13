using System.Text.Json.Serialization;

namespace Visibeam.Analytics.Funnels;

public sealed record FunnelResult(IReadOnlyList<FunnelStepResult> Steps, long? MedianSeconds)
{
    [JsonIgnore]
    public long Entered => Steps[0].Visitors;

    [JsonIgnore]
    public long Completed => Steps[^1].Visitors;

    [JsonIgnore]
    public double? Rate => Entered == 0 ? null : (double)Completed / Entered;
}

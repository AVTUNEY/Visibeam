using System.Text.Json.Serialization;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Analytics.Vitals;

public sealed record VitalSummary(WebVital Vital, VitalSpread Spread, long Good, long Fair, long Poor)
{
    [JsonIgnore]
    public VitalGrade? Grade => Spread.Typical is { } typical ? VitalThreshold.Of(Vital).Grade(typical) : null;
}

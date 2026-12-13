using System.Text.Json.Serialization;
using Visibeam.Analytics.Funnels;
using Visibeam.Analytics.Goals;

namespace Visibeam.Web.Features.SavedReports;

public sealed record ConversionTotals(long Entered, long Converted, long? Completions, long? MedianSeconds)
{
    [JsonIgnore]
    public double? Rate => Entered == 0 ? null : (double)Converted / Entered;

    public static ConversionTotals? Of(GoalResult? goal) =>
        goal is null ? null : new(goal.Visitors, goal.Converted, goal.Completions, goal.MedianSeconds);

    public static ConversionTotals? Of(FunnelResult? funnel) =>
        funnel is null ? null : new(funnel.Entered, funnel.Completed, null, funnel.MedianSeconds);
}

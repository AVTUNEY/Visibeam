using Visibeam.Analytics.Goals;

namespace Visibeam.Web.Api.Contracts;

internal sealed record GoalNumbers(long Visitors, long Converted, long Completions, double? Rate, long? MedianSeconds)
{
    public static GoalNumbers Of(GoalResult result) => new(result.Visitors, result.Converted, result.Completions, result.Rate, result.MedianSeconds);
}

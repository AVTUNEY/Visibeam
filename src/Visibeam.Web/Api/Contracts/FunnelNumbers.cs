using Visibeam.Analytics.Funnels;

namespace Visibeam.Web.Api.Contracts;

internal sealed record FunnelNumbers(long Entered, long Completed, double? Rate, long? MedianSeconds, IReadOnlyList<FunnelStepResult> Steps)
{
    public static FunnelNumbers Of(FunnelResult result) => new(result.Entered, result.Completed, result.Rate, result.MedianSeconds, result.Steps);
}

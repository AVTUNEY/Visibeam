using Visibeam.Domain.Signals;

namespace Visibeam.Analytics.Alerts;

public sealed record WindowNumbers(long Visitors, long Visits, long Views, long Bounces, long Events)
{
    public static WindowNumbers None { get; } = new(0, 0, 0, 0, 0);

    public double? Of(AlertMetric metric) => metric switch
    {
        AlertMetric.Visitors => Visitors,
        AlertMetric.Views => Views,
        AlertMetric.Event => Events,
        _ => Visits == 0 ? null : (double)Bounces / Visits,
    };
}

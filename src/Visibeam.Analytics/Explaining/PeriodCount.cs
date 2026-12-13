using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Explaining;

public readonly record struct PeriodCount(long Visitors, long Views, long SquaredViews)
{
    public long Of(HeadlineMetric metric) => metric == HeadlineMetric.Views ? Views : Visitors;

    public double Variance(HeadlineMetric metric) => metric == HeadlineMetric.Views ? SquaredViews : Visitors;
}

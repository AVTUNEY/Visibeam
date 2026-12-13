using Visibeam.Domain.Signals;
using Visibeam.Web.Features.Alerts;

namespace Visibeam.Web.Tests.Signals;

public sealed class AlertFormTests
{
    [Theory]
    [InlineData(AlertMetric.Visitors, "1,000", 1000.0)]
    [InlineData(AlertMetric.Visitors, "1 000", 1000.0)]
    [InlineData(AlertMetric.Visitors, "1.000.000", 1_000_000.0)]
    [InlineData(AlertMetric.Visitors, " 250 ", 250.0)]
    [InlineData(AlertMetric.Visitors, "1,0000", 1.0)]
    [InlineData(AlertMetric.Visitors, "many", null)]
    [InlineData(AlertMetric.BounceRate, "37,125", 0.37125)]
    [InlineData(AlertMetric.BounceRate, "40", 0.4)]
    public void Threshold_IsReadTheWayPeopleWriteNumbers(AlertMetric metric, string typed, double? expected) =>
        Assert.Equal(expected, new AlertForm { Metric = metric, Threshold = typed }.Condition.Threshold);
}

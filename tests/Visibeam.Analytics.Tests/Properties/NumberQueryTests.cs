using Visibeam.Analytics.Properties;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Properties;

public sealed class NumberQueryTests(TestDatabase database)
{
    private static readonly PropertySubject _buy = PropertySubject.Events("buy");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Totals_DescribeTheNumbers()
    {
        var site = await PropertyTraffic.FillAsync(database);

        var statistics = await site.QueryAsync(session => NumberQuery.TotalsAsync(session, site.Scope(), _buy, "price", Token));

        Assert.Equal((3, 10, 20.5, 40, 70.5), (statistics.Count, statistics.Minimum, statistics.Median, statistics.Maximum, statistics.Sum));
        Assert.Equal(23.5, statistics.Average!.Value, 6);
        Assert.Equal(38.05, statistics.Percentile95!.Value, 6);
    }

    [Fact]
    public async Task Series_LeavesEmptyBucketsWithoutValues()
    {
        var site = await PropertyTraffic.FillAsync(database);
        var scope = site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(3));

        var points = await site.QueryAsync(session => NumberQuery.SeriesAsync(session, scope, _buy, "price", BucketUnit.Hour, Token));

        Assert.Equal([2, 0, 1], points.Select(static point => point.Statistics.Count));
        Assert.Equal([30.5, null, 40], points.Select(static point => point.Statistics.Sum));
        Assert.Equal([15.25, null, 40], points.Select(static point => point.Statistics.Average));
    }

    [Fact]
    public async Task Sessions_HaveNumbersToo()
    {
        var site = await PropertyTraffic.FillAsync(database);

        var statistics = await site.QueryAsync(session => NumberQuery.TotalsAsync(session, site.Scope(), PropertySubject.Sessions, "seats", Token));

        Assert.Equal((1, 3d), (statistics.Count, statistics.Sum));
    }
}

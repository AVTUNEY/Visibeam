using Visibeam.Analytics.Properties;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests.Properties;

public sealed class DateQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Dates_AreCountedPerLocalDay()
    {
        var site = await PropertyTraffic.FillAsync(database);
        var scope = site.Scope() with { TimeZone = "Asia/Tbilisi" };

        var dates = await site.QueryAsync(session => DateQuery.RunAsync(session, scope, PropertySubject.Events("buy"), "due", Token));

        Assert.Equal((3, EventBuilder.Start, EventBuilder.Start.AddDays(2), BucketUnit.Day), (dates.Count, dates.Earliest, dates.Latest, dates.Unit));
        Assert.Equal([1, 1, 1], dates.Points.Select(static point => point.Count));
        Assert.Equal(new(2026, 3, 9, 20, 0, 0, TimeSpan.Zero), dates.Points[0].At);
    }

    [Theory]
    [InlineData("0001-01-01", "2026-01-01")]
    [InlineData("9999-12-31", "9999-12-31")]
    [InlineData("1000-01-01", "2026-01-01")]
    public async Task ExtremeDates_AreNotDrawn(string first, string last)
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(Due(site, 0, first), Due(site, 1, last));

        var dates = await site.QueryAsync(session => DateQuery.RunAsync(session, site.Scope(), PropertySubject.Events(null), "due", Token));

        Assert.Equal(2, dates.Count);
        Assert.Empty(dates.Points);
    }

    private static Ingestion.Events.CollectedEvent Due(TestSite site, int minute, string day) =>
        site.Events.Custom(minute, "order") with { Properties = [new("due", PropertyKind.Date, null, Date: new(DateOnly.Parse(day, null).ToDateTime(default), TimeSpan.Zero))] };
}

using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class SeriesQueryTests(TestDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Buckets_AreFilledAndCountVisitorsOnce()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(0), site.Events.View(10), site.Events.View(130), site.Events.Custom(131, "x"));

        var points = await RunAsync(site, site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(4)), BucketUnit.Hour);

        Assert.Equal([2, 0, 1, 0], points.Select(static point => point.Views));
        Assert.Equal([1, 0, 1, 0], points.Select(static point => point.Visitors));
    }

    [Theory]
    [InlineData("America/New_York", "2026-03-08", 23)]
    [InlineData("America/New_York", "2026-11-01", 25)]
    [InlineData("Asia/Tbilisi", "2026-03-08", 24)]
    public async Task Days_HaveTheHoursTheClockGivesThem(string zone, string day, int hours)
    {
        var site = await TestSite.CreateAsync(database);
        var range = RangeSelection.Parse($"{day}..{day}")!.Resolve(EventBuilder.Start, TimeZoneInfo.FindSystemTimeZoneById(zone), DayOfWeek.Monday, null);

        Assert.Equal(hours, (await RunAsync(site, site.Scope(range.From, range.Until, zone), BucketUnit.Hour)).Count);
        Assert.Single(await RunAsync(site, site.Scope(range.From, range.Until, zone), BucketUnit.Day));
    }

    [Fact]
    public async Task Days_StartAtTheViewersMidnight()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(site.Events.View(9 * 60), site.Events.View(11 * 60));
        var from = new DateTimeOffset(2026, 3, 9, 20, 0, 0, TimeSpan.Zero);

        var points = await RunAsync(site, site.Scope(from, from.AddDays(2), "Asia/Tbilisi"), BucketUnit.Day);

        Assert.Equal([new(from, 1, 1), new(from.AddDays(1), 1, 1)], points);
    }

    [Theory]
    [InlineData("Africa/Cairo", "2026-04-23..2026-04-26", BucketUnit.Day)]
    [InlineData("America/Santiago", "2026-09-05..2026-09-08", BucketUnit.Day)]
    [InlineData("America/Havana", "2024-11-02..2024-11-04", BucketUnit.Day)]
    [InlineData("America/Havana", "2024-11-02..2024-11-04", BucketUnit.Hour)]
    [InlineData("Australia/Lord_Howe", "2026-04-05..2026-04-05", BucketUnit.Hour)]
    [InlineData("Australia/Lord_Howe", "2026-10-04..2026-10-04", BucketUnit.Hour)]
    [InlineData("Africa/Cairo", "2026-04-01..2026-06-30", BucketUnit.Month)]
    public async Task EveryView_LandsInABucket_WhenTheClockChanges(string zone, string days, BucketUnit unit)
    {
        var site = await TestSite.CreateAsync(database);
        var range = RangeSelection.Parse(days)!.Resolve(EventBuilder.Start, TimeZoneInfo.FindSystemTimeZoneById(zone), DayOfWeek.Monday, null);
        var minutes = Enumerable.Range(0, (int)(range.Length.TotalMinutes / 10)).Select(static step => step * 10).ToArray();
        var first = (int)(range.From - EventBuilder.Start).TotalMinutes;
        await site.StoreAsync([.. minutes.Select(minute => site.Events.View(first + minute))]);

        var points = await RunAsync(site, site.Scope(range.From, range.Until, zone), unit);

        var ends = points.Skip(1).Select(static point => point.At).Append(range.Until);
        Assert.Equal(range.From, points[0].At);
        Assert.Equal(points.Zip(ends, static (point, end) => (long)(end - point.At).TotalMinutes / 10), points.Select(static point => point.Views));
    }

    private static Task<IReadOnlyList<SeriesPoint>> RunAsync(TestSite site, ReportScope scope, BucketUnit unit) =>
        site.QueryAsync(session => SeriesQuery.RunAsync(session, scope, unit, Token));
}

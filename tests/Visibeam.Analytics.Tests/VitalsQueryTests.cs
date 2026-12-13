using Visibeam.Analytics.Vitals;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class VitalsQueryTests(TestDatabase database)
{
    private static readonly Guid _other = Guid.Parse("30000000-0000-0000-0000-000000000003");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Summary_GivesPercentilesAndGradesOfEachVital()
    {
        var site = await FilledAsync();

        var summary = await site.QueryAsync(session => VitalsSummaryQuery.RunAsync(session, site.Scope(), Token));

        var paint = summary.Single(static item => item.Vital == WebVital.Lcp);
        Assert.Equal(new VitalSpread(3000, 4000, 4800, 5), paint.Spread);
        Assert.Equal((2L, 2L, 1L, VitalGrade.Fair), (paint.Good, paint.Fair, paint.Poor, paint.Grade));
        var shift = summary.Single(static item => item.Vital == WebVital.Cls);
        Assert.Equal((0.1, VitalGrade.Good, 1L), (shift.Spread.Typical, shift.Grade, shift.Spread.Measured));
        var interaction = summary.Single(static item => item.Vital == WebVital.Inp);
        Assert.Equal((new VitalSpread(null, null, null, 0), null), (interaction.Spread, interaction.Grade));
    }

    [Fact]
    public async Task Series_LeavesBucketsWithoutMeasurementsEmpty()
    {
        var site = await FilledAsync();

        var points = await site.QueryAsync(session =>
            VitalsSeriesQuery.RunAsync(session, site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(3)), WebVital.Lcp, BucketUnit.Hour, Token));

        Assert.Equal([3250, null, 5000], points.Select(static point => point.Spread.Typical));
        Assert.Equal([4, 0, 1], points.Select(static point => point.Spread.Measured));
    }

    [Fact]
    public async Task Lists_AreSortedByTheSlowestAndFollowFilters()
    {
        var site = await FilledAsync();

        var rows = await ListAsync(site, site.Scope(), VitalOrder.Slowest);
        Assert.Equal([("/slow", 4750, 2), ("/", 2500, 3)], rows.Select(static row => (row.Value, row.Spread.Typical, row.Spread.Measured)));
        Assert.Equal(["/", "/slow"], (await ListAsync(site, site.Scope(), VitalOrder.Most)).Select(static row => row.Value));

        var slow = site.Scope(filters: new ReportFilter(FilterField.Path, FilterOperator.Is, ["/slow"]));
        Assert.Equal(["/slow"], (await ListAsync(site, slow, VitalOrder.Most)).Select(static row => row.Value));
        var entered = site.Scope(filters: new ReportFilter(FilterField.EntryPage, FilterOperator.Is, ["/entry"]));
        Assert.Equal([("/slow", 1L)], (await ListAsync(site, entered, VitalOrder.Most)).Select(static row => (row.Value, row.Spread.Measured)));
    }

    [Fact]
    public async Task Queries_SeeNothingOfAnotherWorkspace()
    {
        var mine = await TestSite.CreateAsync(database);
        var theirs = await FilledAsync();

        Assert.All(await mine.QueryAsync(session => VitalsSummaryQuery.RunAsync(session, theirs.Scope(), Token)), static item => Assert.Equal(0, item.Spread.Measured));
        Assert.Empty(await mine.QueryAsync(session => VitalsListQuery.RunAsync(session, theirs.Scope(), WebVital.Lcp, FilterField.Path, VitalOrder.Most, 10, Token)));
        Assert.All(
            await mine.QueryAsync(session => VitalsSeriesQuery.RunAsync(session, theirs.Scope(), WebVital.Lcp, BucketUnit.Day, Token)),
            static point => Assert.Equal(0, point.Spread.Measured));
    }

    private static Task<IReadOnlyList<VitalRow>> ListAsync(TestSite site, ReportScope scope, VitalOrder order) =>
        site.QueryAsync(session => VitalsListQuery.RunAsync(session, scope, WebVital.Lcp, FilterField.Path, order, 10, Token));

    private async Task<TestSite> FilledAsync()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            site.Events.View(0),
            site.Events.Vitals(1, Paint(1000)),
            site.Events.Vitals(2, Paint(2000)),
            site.Events.Vitals(3, Paint(3000) with { Cls = 0.1 }),
            site.Events.View(4, _other, "/entry"),
            site.Events.Vitals(5, Paint(4000), _other, "/slow"),
            site.Events.Vitals(130, Paint(5000), path: "/slow"));
        return site;
    }

    private static WebVitals Paint(double milliseconds) => new(milliseconds, null, null, null, null);
}

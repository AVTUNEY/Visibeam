using Visibeam.Analytics.Errors;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Ingestion.Events;
using Visibeam.Testing;

namespace Visibeam.Analytics.Tests;

public sealed class ErrorQueryTests(TestDatabase database)
{
    private static readonly Guid _other = Guid.Parse("30000000-0000-0000-0000-000000000004");
    private static readonly Guid _broken = EventBuilder.IssueId("broken");
    private static readonly PageRequest _page = new(1, 10);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Totals_CountOccurrencesVisitsAndIssues()
    {
        var site = await FilledAsync();

        Assert.Equal(new(5, 3, 2), await TotalsAsync(site, ErrorFilter.None));
        Assert.Equal(new(4, 3, 1), await TotalsAsync(site, new() { Issue = _broken }));
        Assert.Equal(new(1, 1, 1), await TotalsAsync(site, new() { Release = "2.0" }));
        Assert.Equal(new(1, 1, 1), await TotalsAsync(site, new() { Environment = "staging" }));
        Assert.Equal(new(1, 1, 1), await TotalsAsync(site, new() { Search = "TYPEERROR: oth" }));
        Assert.Equal(new(0, 0, 0), await TotalsAsync(site, new() { Search = "%" }));
        Assert.Equal(new(0, 0, 0), await TotalsAsync(site, new() { Status = IssueStatus.Resolved }));
        Assert.Equal(new(2, 1, 1), await TotalsAsync(site, ErrorFilter.None, new ReportFilter(FilterField.Path, FilterOperator.Is, ["/pay"])));
    }

    [Fact]
    public async Task List_IsSortedAndPaged()
    {
        var site = await FilledAsync();

        var latest = await ListAsync(site, IssueOrder.LastSeen, false, _page);
        Assert.Equal(["broken", "other"], latest.Rows.Select(static row => row.Issue.Message));
        Assert.Equal((4L, 3L, EventBuilder.Start.AddMinutes(1), EventBuilder.Start.AddMinutes(120)),
            (latest.Rows[0].Occurrences, latest.Rows[0].Visits, latest.Rows[0].Issue.FirstSeenAt, latest.Rows[0].Issue.LastSeenAt));
        Assert.Equal(["other", "broken"], (await ListAsync(site, IssueOrder.Occurrences, true, _page)).Rows.Select(static row => row.Issue.Message));
        var second = await ListAsync(site, IssueOrder.Visits, false, new(2, 1));
        Assert.Equal((2L, "other"), (second.Total, Assert.Single(second.Rows).Issue.Message));
    }

    [Fact]
    public async Task Series_AndValuesCountOccurrences()
    {
        var site = await FilledAsync();

        var points = await site.QueryAsync(session => ErrorSeriesQuery.RunAsync(
            session, site.Scope(EventBuilder.Start, EventBuilder.Start.AddHours(3)), ErrorFilter.None, BucketUnit.Hour, Token));
        Assert.Equal([(4L, 2L), (0L, 0L), (1L, 1L)], points.Select(static point => (point.Occurrences, point.Visits)));
        Assert.Equal([new("1.0", 1), new("2.0", 1)], await ValuesAsync(site, ErrorField.Release));
        Assert.Equal([new("/", 3), new("/pay", 2)], await ValuesAsync(site, ErrorField.Page));
        Assert.Equal([new("Chrome", 5)], await ValuesAsync(site, ErrorField.Browser));
        Assert.Equal([new("staging", 1)], await ValuesAsync(site, ErrorField.Environment));
    }

    [Fact]
    public async Task Occurrence_ShowsWhatWasReported()
    {
        var site = await FilledAsync();
        var list = await site.QueryAsync(session => OccurrenceListQuery.RunAsync(session, site.Scope(), new() { Issue = _broken }, _page, Token));
        Assert.Equal((4L, EventBuilder.Start.AddMinutes(120)), (list.Total, list.Rows[0].At));

        var latest = (await site.QueryAsync(session => OccurrenceQuery.RunAsync(session, site.Scope(), new() { Issue = _broken }, null, Token))).Occurrence!;
        Assert.Equal(list.Rows[0].Id, latest.Id);
        var first = (await site.QueryAsync(session => OccurrenceQuery.RunAsync(session, site.Scope(), new() { Issue = _broken }, list.Rows[^1].Id, Token))).Occurrence!;
        Assert.Equal([new ErrorFrame("a.js", "pay", 1, 2)], first.Frames);
        Assert.Equal([new ErrorTag("area", "cart")], first.Tags);
        Assert.Equal(("1.0", "Chrome", "/", "at pay (a.js:1:2)"), (first.Release, first.Browser, first.Path, first.Stack));
        Assert.Null((await site.QueryAsync(session => OccurrenceQuery.RunAsync(session, site.Scope(), ErrorFilter.None, Guid.NewGuid(), Token))).Occurrence);
    }

    [Fact]
    public async Task Queries_SeeNothingOfAnotherWorkspace()
    {
        var mine = await TestSite.CreateAsync(database);
        var theirs = await FilledAsync();

        Assert.Equal(new(0, 0, 0), await mine.QueryAsync(session => ErrorTotalsQuery.RunAsync(session, theirs.Scope(), ErrorFilter.None, Token)));
        Assert.Empty((await mine.QueryAsync(session => IssueListQuery.RunAsync(session, theirs.Scope(), ErrorFilter.None, IssueOrder.LastSeen, false, _page, Token))).Rows);
        Assert.Null((await mine.QueryAsync(session => IssueQuery.RunAsync(session, theirs.Tenant.SiteId, _broken, Token))).Issue);
        Assert.NotNull((await theirs.QueryAsync(session => IssueQuery.RunAsync(session, theirs.Tenant.SiteId, _broken, Token))).Issue);
        Assert.Empty((await mine.QueryAsync(session => OccurrenceListQuery.RunAsync(session, theirs.Scope(), ErrorFilter.None, _page, Token))).Rows);
        Assert.Null((await mine.QueryAsync(session => OccurrenceQuery.RunAsync(session, theirs.Scope(), ErrorFilter.None, null, Token))).Occurrence);
        Assert.Empty(await mine.QueryAsync(session => ErrorValuesQuery.RunAsync(session, theirs.Scope(), ErrorFilter.None, ErrorField.Release, 10, Token)));
        Assert.All(
            await mine.QueryAsync(session => ErrorSeriesQuery.RunAsync(session, theirs.Scope(), ErrorFilter.None, BucketUnit.Day, Token)),
            static point => Assert.Equal(0, point.Occurrences));
    }

    private static Task<ErrorTotals> TotalsAsync(TestSite site, ErrorFilter filter, params ReportFilter[] filters) =>
        site.QueryAsync(session => ErrorTotalsQuery.RunAsync(session, site.Scope(filters: filters), filter, Token));

    private static Task<IssueList> ListAsync(TestSite site, IssueOrder order, bool isAscending, PageRequest page) =>
        site.QueryAsync(session => IssueListQuery.RunAsync(session, site.Scope(), ErrorFilter.None, order, isAscending, page, Token));

    private static Task<IReadOnlyList<ErrorValue>> ValuesAsync(TestSite site, ErrorField field) =>
        site.QueryAsync(session => ErrorValuesQuery.RunAsync(session, site.Scope(), ErrorFilter.None, field, 10, Token));

    private async Task<TestSite> FilledAsync()
    {
        var site = await TestSite.CreateAsync(database);
        await site.StoreAsync(
            site.Events.View(0),
            With(site.Events.Error(1, "broken"), static error => error with
            {
                Release = "1.0",
                Stack = "at pay (a.js:1:2)",
                Frames = [new("a.js", "pay", 1, 2)],
                Tags = [new("area", "cart")],
            }),
            With(site.Events.Error(2, "other"), static error => error with { Environment = "staging" }),
            site.Events.Error(3, "broken", _other, "/pay"),
            With(site.Events.Error(4, "broken", _other, "/pay"), static error => error with { Release = "2.0" }),
            site.Events.Error(120, "broken"));
        return site;
    }

    private static CollectedEvent With(CollectedEvent collected, Func<ErrorReport, ErrorReport> change) => collected with { Error = change(collected.Error!) };
}

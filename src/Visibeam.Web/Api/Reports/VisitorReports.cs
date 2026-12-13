using Visibeam.Analytics.Attribution;
using Visibeam.Analytics.Journeys;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Realtime;
using Visibeam.Analytics.Series;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Reporting;
using Visibeam.Web.Api.Contracts;
using Visibeam.Web.Features.Attribution;
using Visibeam.Web.Features.Journeys;
using Visibeam.Web.Features.Realtime;
using Visibeam.Web.Features.Reports;

namespace Visibeam.Web.Api.Reports;

internal static class VisitorReports
{
    private const int AttributionRows = 50;
    private const int RealtimeRows = 20;

    public static async Task<Reading<Journeys>> JourneysAsync(ApiReport report, JourneyQueryChoices choices)
    {
        var request = new JourneyChoices(report.Address).Request;
        var found = await report.ReadAsync(session => JourneyQuery.RunAsync(session, report.Scope, request, report.Cancellation));
        return new Journeys(
            report.Period,
            found.Visits,
            found.Paths,
            [.. found.Common.Select(static path => new Journey([.. path.Steps.Select(static step => new JourneyPoint(step.IsEvent, step.Name))], path.Visits))]);
    }

    public static async Task<Reading<Attribution>> AttributionAsync(ApiReport report, AttributionQueryChoices choices)
    {
        var chosen = new AttributionChoices(report.Address);
        if (chosen.Conversion is not { } conversion)
        {
            return ApiProblems.Invalid(ApiTexts.Of("problem.GoalRequired"));
        }

        var found = await report.ReadAsync(
            session => AttributionQuery.RunAsync(session, report.Scope, conversion, chosen.Model, AttributionRows, report.Cancellation));
        return new Attribution(
            report.Period,
            chosen.Model,
            found.Conversions,
            found.Visitors,
            found.Visits,
            found.Credited,
            [.. found.Rows.Select(static row => new AttributionCredit(row.Source, row.Value, row.Visitors))]);
    }

    public static async Task<Reading<Listing<NamedValue>>> ValuesAsync(ApiReport report, ValuesQuery choices, ValueSuggestions suggestions)
    {
        var field = choices.Field?.Value ?? FilterField.Path;
        var found = await suggestions.FindAsync(report.Request.Context, report.Address, field, choices.Search ?? "", report.Cancellation);
        return new Listing<NamedValue>([.. found.Select(value => new NamedValue(field, value.Value, value.Name))]);
    }

    public static Task<Reading<Realtime>> RealtimeAsync(ApiReport report) => report.ReadAsync<Reading<Realtime>>(async session =>
    {
        var (now, cancellationToken) = (report.Request.Now, report.Cancellation);
        var scope = report.Scope with { Range = RealtimeWindow.Recent(now) };
        var active = await SessionTotalsQuery.RunAsync(session, scope with { Range = RealtimeWindow.Active(now) }, cancellationToken);
        var totals = await SessionTotalsQuery.RunAsync(session, scope, cancellationToken);
        var series = await SeriesQuery.RunAsync(session, scope, BucketUnit.Minute, cancellationToken);
        var feed = await RecentEventsQuery.RunAsync(session, scope, RealtimeLoader.FeedRows, cancellationToken);
        var lists = new List<RealtimeList>();
        foreach (var kind in RealtimeLoader.Kinds)
        {
            var rows = await ListQuery.RunAsync(session, scope, kind, RealtimeRows, cancellationToken);
            lists.Add(new(kind, [.. rows.Select(row => new ValueVisitors(report.Name(ListFields.Of(kind), row.Value), row.Country, row.Visitors))]));
        }

        return new Realtime(
            now,
            active.Visitors,
            totals,
            [.. series.Select(point => new TrafficPoint(report.Local(point.At), point.Visitors, point.Views))],
            lists,
            [.. feed.Select(static item => new RealtimeEvent(item.Id, item.SessionId, item.At, item.Kind, item.Name, item.Path, item.Visitor))]);
    });
}

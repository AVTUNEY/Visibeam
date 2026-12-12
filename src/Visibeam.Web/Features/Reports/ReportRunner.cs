using System.Globalization;
using Npgsql;
using Visibeam.Analytics.Activity;
using Visibeam.Domain.Audiences;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Features.Reports;

public sealed partial class ReportRunner(TenantSessions sessions, TimeProvider clock, ILogger<ReportRunner> logger)
{
    public async Task<ReportRequest> PrepareAsync(SiteContext context, ReportAddress address, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var activity = await TryAsync(context, session => SiteActivityQuery.RunAsync(session, context.Site.Id, now, cancellationToken), cancellationToken);
        var range = Resolve(address.Range, context, now, activity?.FirstEventAt);
        var scope = new ReportScope(context.Site.Id, range, context.Zone.Id, Filters(context, address, now, activity?.FirstEventAt));
        var compared = address.Range.Preset == RangePreset.AllTime ? null : Comparison.For(address.Comparison, range, now, context.Zone);
        return new(context, address, now, activity, scope, compared is { } earlier ? scope with { Range = earlier } : null, Buckets.DefaultFor(range));
    }

    public async Task<T?> TryAsync<T>(SiteContext context, Func<TenantSession, Task<T>> query, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            await using var session = await sessions.OpenAsync(context.Access, cancellationToken);
            return await query(session);
        }
        catch (NpgsqlException exception)
        {
            QueryFailed(exception);
            return null;
        }
    }

    private static DateRange Resolve(RangeSelection selection, SiteContext context, DateTimeOffset now, DateTimeOffset? firstEventAt) =>
        selection.Resolve(now, context.Zone, CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek, firstEventAt);

    private static FilterSet Filters(SiteContext context, ReportAddress address, DateTimeOffset now, DateTimeOffset? firstEventAt)
    {
        var filters = address.Filters;
        if (context.Find(address.Segment, AudienceKind.Segment) is { } segment)
        {
            filters = filters with { Segment = segment.Definition.ToFilters() };
        }

        if (context.Find(address.Cohort, AudienceKind.Cohort) is { Definition: { Action: { } action } definition })
        {
            var selection = RangeSelection.Parse(definition.Range) ?? RangeSelection.Default;
            filters = filters with { Cohort = new(Resolve(selection, context, now, firstEventAt), action, definition.ToFilters()) };
        }

        return filters;
    }

    [LoggerMessage(3001, LogLevel.Error, "A part of a report could not be loaded.")]
    private partial void QueryFailed(Exception exception);
}

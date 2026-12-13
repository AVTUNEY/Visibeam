using System.Globalization;
using Visibeam.Analytics.Activity;
using Visibeam.Domain.Audiences;
using Visibeam.Domain.Reporting;
using Visibeam.Storage;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Features.Reports;

public sealed partial class ReportRunner(TenantSessions sessions, TimeProvider clock, ILogger<ReportRunner> logger)
{
    public async Task<ReportRequest> PrepareAsync(SiteContext context, ReportAddress wanted, CancellationToken cancellationToken)
    {
        var address = context.Limit(wanted);
        var now = clock.GetUtcNow();
        var activity = await TryAsync(context, session => SiteActivityQuery.RunAsync(session, context.Site.Id, now, cancellationToken), cancellationToken);
        var range = Resolve(address.Range, context, now, activity?.FirstEventAt);
        var scope = new ReportScope(context.Site.Id, range, context.Zone.Id, Filters(context, address, now, activity?.FirstEventAt));
        var compared = address.Range.Preset == RangePreset.AllTime ? null : Comparison.For(address.Comparison, range, now, context.Zone);
        return new(context, address, now, activity, scope, compared is { } earlier ? scope with { Range = earlier } : null, Buckets.DefaultFor(range));
    }

    public Task<T?> TryAsync<T>(SiteContext context, Func<TenantSession, Task<T>> query, CancellationToken cancellationToken)
        where T : class => TryAsync(context.Access, query, cancellationToken);

    public Task<T?> TryAsync<T>(WorkspaceAccess access, Func<TenantSession, Task<T>> query, CancellationToken cancellationToken)
        where T : class => TryAsync(async () =>
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            return await query(session);
        });

    public async Task<T?> TryAsync<T>(Func<Task<T>> load)
        where T : class
    {
        try
        {
            return await load();
        }
        catch (Exception exception) when (StorageFaults.IsFault(exception))
        {
            QueryFailed(exception);
            return null;
        }
    }

    public static FilterSet Narrow(FilterSet filters, Audience audience, SiteContext context, DateTimeOffset now, DateTimeOffset? firstEventAt)
    {
        var definition = audience.Definition;
        if (definition.Action is not { } action)
        {
            return filters with { Segment = definition.ToFilters() };
        }

        var selection = RangeSelection.Parse(definition.Range) ?? RangeSelection.Default;
        return filters with { Cohort = new(Resolve(selection, context, now, firstEventAt), action, definition.ToFilters()) };
    }

    public static DateRange Resolve(RangeSelection selection, SiteContext context, DateTimeOffset now, DateTimeOffset? firstEventAt) =>
        selection.Resolve(now, context.Zone, CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek, firstEventAt);

    private static FilterSet Filters(SiteContext context, ReportAddress address, DateTimeOffset now, DateTimeOffset? firstEventAt)
    {
        var filters = address.Filters;
        foreach (var audience in new[] { context.Find(address.Segment, AudienceKind.Segment), context.Find(address.Cohort, AudienceKind.Cohort) })
        {
            filters = audience is null ? filters : Narrow(filters, audience, context, now, firstEventAt);
        }

        return filters;
    }

    [LoggerMessage(3001, LogLevel.Error, "A part of a report could not be loaded.")]
    private partial void QueryFailed(Exception exception);
}

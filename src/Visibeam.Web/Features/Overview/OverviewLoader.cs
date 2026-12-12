using System.Globalization;
using Npgsql;
using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Configuration;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Web.Features.Overview;

public sealed partial class OverviewLoader(TenantSessions sessions, TimeProvider clock, ILogger<OverviewLoader> logger)
{
    public const int RowsPerList = 8;

    private const int AllCountries = 300;

    public async Task<OverviewData> LoadAsync(
        WorkspaceAccess access, Site site, OverviewAddress address, TimeZoneInfo zone, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var activity = await TryAsync(access, session => SiteActivityQuery.RunAsync(session, site.Id, now, cancellationToken), cancellationToken);
        var range = address.Range.Resolve(now, zone, CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek, activity?.FirstEventAt);
        var unit = Buckets.DefaultFor(range);
        var compared = address.Range.Preset == RangePreset.AllTime ? null : Comparison.For(address.Comparison, range, now);
        var data = new OverviewData { Url = address.Url, LoadedAt = now, Range = range, ComparedRange = compared, Unit = unit, Activity = activity };
        if (data.IsWaiting)
        {
            return data;
        }

        var scope = new ReportScope(site.Id, range, zone.Id, new() { Fields = address.Filters });
        var headline = TryAsync(access, session => HeadlineQuery.RunAsync(session, scope, cancellationToken), cancellationToken);
        var series = TryAsync(access, session => SeriesQuery.RunAsync(session, scope, unit, cancellationToken), cancellationToken);
        var before = compared is { } earlier ? scope with { Range = earlier } : null;
        var headlineBefore = before is null ? null : TryAsync(access, session => HeadlineQuery.RunAsync(session, before, cancellationToken), cancellationToken);
        var seriesBefore = before is null ? null : TryAsync(access, session => SeriesQuery.RunAsync(session, before, unit, cancellationToken), cancellationToken);
        var lists = LoadListsAsync(access, scope, address, cancellationToken);
        return data with
        {
            Headline = await headline,
            Series = await series,
            HeadlineBefore = headlineBefore is null ? null : await headlineBefore,
            SeriesBefore = seriesBefore is null ? null : await seriesBefore,
            Lists = await lists,
        };
    }

    private async Task<Dictionary<ListKind, IReadOnlyList<ListRow>?>> LoadListsAsync(
        WorkspaceAccess access, ReportScope scope, OverviewAddress address, CancellationToken cancellationToken)
    {
        ListKind[] kinds =
        [
            ListKind.Channels, ListKind.Referrers, ListKind.Pages, address.PageList, ListKind.Countries, address.PlaceList, ListKind.Devices, address.DeviceList,
        ];
        var lists = await Task.WhenAll(kinds.Distinct().Select(async kind => (
            kind,
            rows: await TryAsync(access, session => ListQuery.RunAsync(session, scope, kind, kind == ListKind.Countries ? AllCountries : RowsPerList, cancellationToken), cancellationToken))));
        return lists.ToDictionary(static list => list.kind, static list => list.rows);
    }

    private async Task<T?> TryAsync<T>(WorkspaceAccess access, Func<TenantSession, Task<T>> query, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            await using var session = await sessions.OpenAsync(access, cancellationToken);
            return await query(session);
        }
        catch (NpgsqlException exception)
        {
            QueryFailed(exception);
            return null;
        }
    }

    [LoggerMessage(3001, LogLevel.Error, "A part of the overview could not be loaded.")]
    private partial void QueryFailed(Exception exception);
}

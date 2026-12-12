using System.Globalization;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Realtime;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Conformance.Products;

internal static class VisibeamSessions
{
    private const int MostRows = 500;

    private static readonly ListKind[] _realtimeLists = [ListKind.Pages, ListKind.Referrers, ListKind.Countries];

    public static async Task<SessionAnswer> ReadAsync(TenantSession session, ReportScope scope, string? find, CancellationToken cancellationToken)
    {
        var search = find is null ? null : new SessionSearch(find, [], []);
        var page = await SessionListQuery.RunAsync(session, scope, search, new(1, MostRows), cancellationToken);
        var rows = new List<SessionRecord>();
        foreach (var row in page.Rows)
        {
            rows.Add(await ReadAsync(session, scope.SiteId, row, cancellationToken));
        }

        return new(await SessionTotalsQuery.RunAsync(session, scope, cancellationToken), page.Total, rows);
    }

    public static async Task<RealtimeAnswer> ReadRealtimeAsync(
        TenantSession session, ReportScope scope, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var recent = scope with { Range = RealtimeWindow.Recent(now) };
        var totals = await SessionTotalsQuery.RunAsync(session, recent, cancellationToken);
        var feed = await RecentEventsQuery.RunAsync(session, recent, MostRows, cancellationToken);
        var lists = new Dictionary<ListKind, IReadOnlyList<ListRow>>();
        foreach (var kind in _realtimeLists)
        {
            lists[kind] = await ListQuery.RunAsync(session, recent, kind, MostRows, cancellationToken);
        }

        return new(totals.Views, totals.Visitors, totals.Events, totals.Countries, feed.Count, lists);
    }

    private static async Task<SessionRecord> ReadAsync(TenantSession session, Guid siteId, SessionRow row, CancellationToken cancellationToken)
    {
        var profile = await SessionProfileQuery.RunAsync(session, siteId, row.Id, cancellationToken)
            ?? throw new InvalidOperationException("A listed session has no profile.");
        var events = await SessionEventsQuery.RunAsync(session, siteId, row.Id, new(1, MostRows), cancellationToken);
        var properties = await SessionPropertiesQuery.RunAsync(session, siteId, row.Id, cancellationToken);
        return new()
        {
            Visits = row.Visits,
            Views = row.Views,
            Events = row.Events,
            First = row.FirstActivityAt,
            Last = row.LastActivityAt,
            Seconds = profile.TotalSeconds,
            Activity = events.Count,
            Identity = profile.Visitor.Identity,
            Browser = row.Visitor.Browser,
            Country = row.Visitor.Country,
            Referrer = profile.FirstReferrer,
            Properties = properties.ToDictionary(static property => property.Key, Text),
        };
    }

    private static string Text(EventProperty property) => property.Number?.ToString("0.####", CultureInfo.InvariantCulture) ?? property.Text ?? "";
}

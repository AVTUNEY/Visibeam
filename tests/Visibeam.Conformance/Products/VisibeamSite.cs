using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Series;
using Visibeam.Analytics.Sites;
using Visibeam.Analytics.Weekly;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Ingestion.Payloads;
using Visibeam.Storage.Tenancy;
using Visibeam.Testing;

namespace Visibeam.Conformance.Products;

internal sealed class VisibeamSite(HttpClient collector, TestDatabase database, TestTenant tenant, BucketLabels labels) : ISite
{
    private const int MostRows = 500;

    private readonly Dictionary<int, Guid> _eventIds = [];

    public async Task<Delivery> SendAsync(TrafficEvent item, CancellationToken cancellationToken)
    {
        using var response = await collector.PostAsJsonAsync(
            VisibeamProduct.CollectPath, Payload(item), CollectorJsonContext.Default.EventPayload, cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return Delivery.Refused;
        }

        response.EnsureSuccessStatusCode();
        if (item.Recorded is { } recording)
        {
            await VisibeamRecording.SendAsync(new(database, tenant), tenant, EventId(item), item, recording);
        }

        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        return answer.GetProperty("status").GetString() switch
        {
            "stored" => Delivery.Accepted,
            "ignored" => Delivery.Ignored,
            var other => throw new InvalidOperationException($"The collector answered '{other}'."),
        };
    }

    public async Task<ReportAnswer> ReadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        await using var session = await database.Sessions.OpenAsync(tenant.Access, cancellationToken);
        var scope = new ReportScope(tenant.SiteId, request.Range, request.Zone, Filters(request));
        var now = TimeProvider.System.GetUtcNow();
        var compared = Comparison.For(request.Compare, request.Range, now, TimeZoneInfo.FindSystemTimeZoneById(request.Zone));
        return new()
        {
            FullLists = await ReadFullListsAsync(session, scope, request, cancellationToken),
            Breakdown = request.Breakdown.Count == 0 ? [] : await BreakdownAsync(session, scope, request.Breakdown, keepsEmpty: true, cancellationToken),
            Headline = request.WantsHeadline ? await HeadlineQuery.RunAsync(session, scope, cancellationToken) : null,
            Comparison = request.WantsHeadline && compared is { } earlier
                ? await HeadlineQuery.RunAsync(session, scope with { Range = earlier }, cancellationToken)
                : null,
            Series = request.WantsSeries ? await ReadSeriesAsync(session, scope, request.Unit, cancellationToken) : [],
            Lists = await ReadListsAsync(session, scope, request, cancellationToken),
            Trend = request.WantsTrend
                ? (await SiteTrendQuery.RunAsync(session, [tenant.SiteId], request.Range, request.Zone, cancellationToken))[tenant.SiteId]
                : null,
            Activity = request.WantsActivity ? await SiteActivityQuery.RunAsync(session, tenant.SiteId, now, cancellationToken) : null,
            Sessions = request.WantsSessions ? await VisibeamSessions.ReadAsync(session, scope, request.Find, cancellationToken) : null,
            Weekly = request.WantsWeekly ? await WeeklyQuery.RunAsync(session, scope, cancellationToken) : [],
            Realtime = request.WantsRealtime ? await VisibeamSessions.ReadRealtimeAsync(session, scope, now, cancellationToken) : null,
            Events = request.Events is { } events
                ? await new VisibeamEventReports(session, scope, request.Unit, labels, cancellationToken).ReadAsync(events)
                : null,
            Behaviour = request.Behaviour is { } behaviour
                ? await new VisibeamBehaviour(session, scope, request.Unit, labels, cancellationToken).ReadAsync(behaviour)
                : null,
            Growth = request.Growth is { } growth
                ? await new VisibeamGrowth(session, scope, compared, request.Unit, labels, cancellationToken).ReadAsync(growth)
                : null,
            Vitals = request.WantsVitals ? await new VisibeamVitals(session, scope, request.Unit, labels, cancellationToken).ReadAsync() : null,
            Recording = request.WantsRecording ? await new VisibeamRecording(session, scope, cancellationToken).ReadAsync(request.Find) : null,
        };
    }

    private static async Task<Dictionary<ListKind, IReadOnlyList<ListRow>>> ReadListsAsync(
        TenantSession session, ReportScope scope, ReportRequest request, CancellationToken cancellationToken)
    {
        var lists = new Dictionary<ListKind, IReadOnlyList<ListRow>>();
        foreach (var kind in request.Lists)
        {
            lists[kind] = Named(kind, await ListQuery.RunAsync(session, scope, kind, MostRows, cancellationToken));
        }

        return lists;
    }

    private static async Task<Dictionary<ListKind, IReadOnlyList<BreakdownRow>>> ReadFullListsAsync(
        TenantSession session, ReportScope scope, ReportRequest request, CancellationToken cancellationToken)
    {
        var lists = new Dictionary<ListKind, IReadOnlyList<BreakdownRow>>();
        foreach (var kind in request.FullLists)
        {
            lists[kind] = await BreakdownAsync(session, scope, [ListFields.Of(kind)], keepsEmpty: false, cancellationToken);
        }

        return lists;
    }

    private static async Task<IReadOnlyList<BreakdownRow>> BreakdownAsync(
        TenantSession session, ReportScope scope, IReadOnlyList<FilterField> fields, bool keepsEmpty, CancellationToken cancellationToken)
    {
        var result = await BreakdownQuery.RunAsync(session, scope, new(new(fields) { KeepsEmpty = keepsEmpty }), cancellationToken);
        return fields is [FilterField.Channel]
            ? [.. result.Rows.Select(static row => row with { Key = new([$"{Enum.Parse<Channel>(row.Key.Values[0])}"], null) })]
            : result.Rows;
    }

    private static FilterSet Filters(ReportRequest request)
    {
        var filters = new FilterSet { Fields = request.Filters };
        return (request.AsSegment ? new() { Segment = filters } : filters) with { Cohort = request.Cohort };
    }

    private async Task<IReadOnlyList<SeriesBucket>> ReadSeriesAsync(
        TenantSession session, ReportScope scope, BucketUnit unit, CancellationToken cancellationToken)
    {
        var points = await SeriesQuery.RunAsync(session, scope, unit, cancellationToken);
        var names = labels.FromInstants(points.Select(static point => point.At), scope.TimeZone, unit);
        return [.. points.Zip(names, static (point, label) => new SeriesBucket(label, point.Visitors, point.Views))];
    }

    private static IReadOnlyList<ListRow> Named(ListKind kind, IReadOnlyList<ListRow> rows) =>
        kind == ListKind.Channels ? [.. rows.Select(static row => row with { Value = $"{Enum.Parse<Channel>(row.Value)}" })] : rows;

    private EventPayload Payload(TrafficEvent item) => new()
    {
        Site = tenant.SiteId,
        Id = EventId(item),
        Kind = item.Vitals is not null ? PayloadKinds.Vitals : item.IsIdentify ? PayloadKinds.Identify : item.Name is null ? PayloadKinds.View : PayloadKinds.Event,
        At = item.At.ToUnixTimeSeconds(),
        Ip = item.Ip,
        UserAgent = item.UserAgent,
        Host = item.Host,
        Url = item.Url,
        Referrer = item.Referrer,
        Title = item.Title,
        Screen = item.Screen,
        Language = item.Language,
        Name = item.Name,
        Tag = item.Tag,
        Visitor = item.Identity,
        Properties = item.Properties is null ? null : JsonSerializer.SerializeToElement(item.Properties),
        Vitals = item.Vitals is { } vitals
            ? new(Value(vitals, "lcp"), Value(vitals, "inp"), Value(vitals, "cls"), Value(vitals, "fcp"), Value(vitals, "ttfb"), Age: null)
            : null,
    };

    private static double? Value(IReadOnlyDictionary<string, double> vitals, string name) => vitals.TryGetValue(name, out var value) ? value : null;

    private Guid EventId(TrafficEvent item)
    {
        if (!_eventIds.TryGetValue(item.Position, out var id))
        {
            _eventIds[item.Position] = id = Guid.CreateVersion7(item.At);
        }

        return id;
    }
}

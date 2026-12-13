using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Visibeam.Analytics.Activity;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Lists;
using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceSite(HttpClient http, string id, bool carriesToken, ReferenceReports reports) : ISite
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private readonly ReferenceRecording _recording = new(http, id);
    private readonly Dictionary<string, string> _tokens = new(StringComparer.Ordinal);

    public async Task<Delivery> SendAsync(TrafficEvent item, CancellationToken cancellationToken)
    {
        if (item.StartsPage)
        {
            _tokens.Remove(item.VisitorKey);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/send") { Content = JsonContent.Create(Body(item), options: _json) };
        if (carriesToken && _tokens.TryGetValue(item.VisitorKey, out var token))
        {
            request.Headers.Add(ReferenceSecrets.CacheHeader, token);
        }

        using var response = await http.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return Delivery.Refused;
        }

        response.EnsureSuccessStatusCode();
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        if (!answer.TryGetProperty("cache", out var cache))
        {
            return Delivery.Ignored;
        }

        _tokens[item.VisitorKey] = cache.GetString()!;
        if (item.Recorded is { } recording)
        {
            await _recording.SendAsync(item, recording, cache.GetString()!, cancellationToken);
        }

        return Delivery.Accepted;
    }

    public async Task<ReportAnswer> ReadAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var query = reports.Query(request) + await SaveAudiencesAsync(request, cancellationToken);
        var stats = request.WantsHeadline ? await GetAsync($"stats?{query}", cancellationToken) : default;
        var lists = new Dictionary<ListKind, IReadOnlyList<ListRow>>();
        foreach (var kind in request.Lists)
        {
            lists[kind] = reports.Rows(kind, await GetAsync($"metrics?{query}&{reports.Type(kind)}", cancellationToken));
        }

        var sessions = reports.Sessions(GetAsync);
        return new()
        {
            FullLists = await ReadFullListsAsync(request, query, cancellationToken),
            Breakdown = request.Breakdown.Count == 0
                ? []
                : reports.Breakdown(request.Breakdown, await GetAsync($"breakdown?{query}&{reports.Fields(request.Breakdown)}", cancellationToken)),
            Headline = request.WantsHeadline ? ReferenceReports.Headline(stats) : null,
            Comparison = request is { WantsHeadline: true, Compare: not Domain.Reporting.ComparisonKind.None } ? ReferenceReports.Headline(stats.GetProperty("comparison")) : null,
            Series = request.WantsSeries ? reports.Series(await GetAsync($"pageviews?{query}", cancellationToken), request.Unit) : [],
            Lists = lists,
            Trend = request.WantsTrend ? ReferenceReports.Trend((await FetchAsync($"/api/websites/charts?ids={id}&{query}", cancellationToken)).GetProperty("data").GetProperty(id)) : null,
            Activity = request.WantsActivity ? await ReadActivityAsync(cancellationToken) : null,
            Sessions = request.WantsSessions ? await sessions.ReadAsync(query, request.Find, cancellationToken) : null,
            Weekly = request.WantsWeekly ? await sessions.ReadWeeklyAsync(query, cancellationToken) : [],
            Realtime = request.WantsRealtime ? ReferenceSessions.Realtime(await FetchAsync($"/api/realtime/{id}?timezone=UTC&unit=minute", cancellationToken)) : null,
            Events = request.Events is { } events
                ? await reports.Events(path => GetAsync(path, cancellationToken), query, request.Unit).ReadAsync(events)
                : null,
            Behaviour = request.Behaviour is { } behaviour
                ? await reports.Behaviour(path => GetAsync(path, cancellationToken), (kind, item) => SaveAsync(kind, item, cancellationToken), query, request.Unit).ReadAsync(behaviour)
                : null,
            Growth = request.Growth is { } growth ? await reports.Growth(path => GetAsync(path, cancellationToken), query, request).ReadAsync(growth) : null,
            Vitals = request.WantsVitals ? await reports.Vitals(path => GetAsync(path, cancellationToken), query, request.Unit).ReadAsync() : null,
            Recording = request.WantsRecording ? await ReadRecordingAsync(request, query, cancellationToken) : null,
        };
    }

    private async Task<Comparing.EventFacts> ReadRecordingAsync(ReportRequest request, string query, CancellationToken cancellationToken)
    {
        var facts = await ReferenceRecording.ReadAsync(path => GetAsync(path, cancellationToken), query);
        var untilNow = reports.Query(request with { Range = new(request.Range.From, TimeProvider.System.GetUtcNow().AddDays(1)) });
        await ReferenceRecording.AddReplaysAsync(facts, path => GetAsync(path, cancellationToken), untilNow, request.Find);
        return facts;
    }

    private async Task<Dictionary<ListKind, IReadOnlyList<BreakdownRow>>> ReadFullListsAsync(
        ReportRequest request, string query, CancellationToken cancellationToken)
    {
        var lists = new Dictionary<ListKind, IReadOnlyList<BreakdownRow>>();
        foreach (var kind in request.FullLists)
        {
            lists[kind] = reports.FullRows(kind, await GetAsync($"metrics/expanded?{query}&{reports.Type(kind)}", cancellationToken));
        }

        return lists;
    }

    private async Task<SiteActivity> ReadActivityAsync(CancellationToken cancellationToken)
    {
        var active = await GetAsync("active", cancellationToken);
        var range = await GetAsync("daterange", cancellationToken);
        return new(Moment(range, "startDate"), Moment(range, "endDate"), ReferenceReports.Number(active.GetProperty("visitors")));
    }

    private async Task<string> SaveAudiencesAsync(ReportRequest request, CancellationToken cancellationToken)
    {
        var segment = request.AsSegment ? $"&segment={await SaveAsync("segments", reports.Segment(request), cancellationToken)}" : "";
        return request.Cohort is { } cohort
            ? $"{segment}&cohort={await SaveAsync("segments", reports.Cohort(request.Name, cohort), cancellationToken)}"
            : segment;
    }

    private async Task<string> SaveAsync(string kind, object item, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync($"/api/websites/{id}/{kind}", item, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken)).GetProperty("id").GetString()!;
    }

    private Task<JsonElement> GetAsync(string path, CancellationToken cancellationToken) => FetchAsync($"/api/websites/{id}/{path}", cancellationToken);

    private async Task<JsonElement> FetchAsync(string path, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken)
            : throw new HttpRequestException($"{(int)response.StatusCode} for {path}: {await response.Content.ReadAsStringAsync(cancellationToken)}");
    }

    private object Body(TrafficEvent item) => new
    {
        type = item.Vitals is not null ? "performance" : item.IsIdentify ? "identify" : "event",
        payload = new
        {
            website = id,
            timestamp = item.At.ToUnixTimeSeconds(),
            ip = item.Ip,
            userAgent = item.UserAgent,
            hostname = item.Host,
            url = item.Url,
            referrer = item.Referrer,
            title = item.Title,
            screen = item.Screen,
            language = item.Language,
            name = item.Name,
            tag = item.Tag,
            id = item.Identity,
            data = item.Properties,
            lcp = Vital(item, "lcp"),
            inp = Vital(item, "inp"),
            cls = Vital(item, "cls"),
            fcp = Vital(item, "fcp"),
            ttfb = Vital(item, "ttfb"),
        },
    };

    private static double? Vital(TrafficEvent item, string name) => item.Vitals?.TryGetValue(name, out var value) == true ? value : null;

    private static DateTimeOffset? Moment(JsonElement range, string name) =>
        range.GetProperty(name) is { ValueKind: JsonValueKind.String } value ? value.GetDateTimeOffset() : null;
}

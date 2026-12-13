using System.Globalization;
using System.Text.Json;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Sites;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceReports(ApiRules api, NameRules names, BucketLabels labels)
{
    private const string ValueField = "x";
    private const string CountField = "y";

    public string Query(ReportRequest request)
    {
        var parameters = new List<KeyValuePair<string, string>>
        {
            new("startAt", Milliseconds(request.Range.From)),
            new("endAt", Milliseconds(request.Range.Until.AddMilliseconds(-1))),
            new("timezone", request.Zone),
            new("unit", $"{request.Unit}".ToLowerInvariant()),
        };
        if (request.Compare != ComparisonKind.None)
        {
            parameters.Add(new("compare", api.Comparisons[request.Compare]));
        }

        foreach (var group in (request.AsSegment ? [] : request.Filters).GroupBy(static filter => filter.Field))
        {
            parameters.AddRange(group.Select((filter, index) => Filter(filter, index)));
        }

        return string.Join('&', parameters.Select(static pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value)}"));
    }

    public object Segment(ReportRequest request) => new { type = "segment", name = request.Name, parameters = new { filters = Saved(request.Filters) } };

    public object Cohort(string name, CohortFilter cohort) => new
    {
        type = "cohort",
        name,
        parameters = new
        {
            filters = Saved(cohort.Filters.Fields),
            dateRange = $"range:{Milliseconds(cohort.Range.From)}:{Milliseconds(cohort.Range.Until.AddMilliseconds(-1))}",
            action = new { type = cohort.Action.Kind == CohortActionKind.Event ? "event" : "path", value = cohort.Action.Value },
        },
    };

    public static SiteTrend Trend(JsonElement site) => new(
        Number(site.GetProperty("total")), [.. site.GetProperty("values").EnumerateArray().Select(Number)]);

    public ReferenceSessions Sessions(Func<string, CancellationToken, Task<JsonElement>> get) => new(get, names);

    public ReferenceEventReports Events(Func<string, Task<JsonElement>> get, string query, BucketUnit unit) => new(get, query, unit, labels);

    public ReferenceBehaviour Behaviour(
        Func<string, Task<JsonElement>> get, Func<string, object, Task<string>> save, string query, BucketUnit unit) => new(get, save, query, unit, labels, api, names);

    public ReferenceGrowth Growth(Func<string, Task<JsonElement>> get, string query, ReportRequest request) =>
        new(get, query, request.Compare != ComparisonKind.None, request.Unit, labels, names);

    public ReferenceVitals Vitals(Func<string, Task<JsonElement>> get, string query, BucketUnit unit) => new(get, query, unit, labels, names);

    public string Type(ListKind kind) => $"type={api.Lists[kind]}";

    public IReadOnlyList<ListRow> Rows(ListKind kind, JsonElement rows) =>
    [
        .. rows.EnumerateArray().Select(row => new ListRow(
            names.For(kind).ToOurs(row.GetProperty(ValueField).GetString()!),
            Number(row.GetProperty(CountField)),
            row.TryGetProperty("country", out var country) ? country.GetString() : null)),
    ];

    public IReadOnlyList<BreakdownRow> FullRows(ListKind kind, JsonElement rows) =>
    [
        .. rows.EnumerateArray().Select(row => new BreakdownRow(
            new([names.For(kind).ToOurs(row.GetProperty("name").GetString()!)], row.TryGetProperty("country", out var country) ? country.GetString() : null),
            Headline(row))),
    ];

    public string Fields(IReadOnlyList<FilterField> fields) =>
        $"fields={Uri.EscapeDataString(JsonSerializer.Serialize(fields.Select(field => api.Filters[field])))}";

    public IReadOnlyList<BreakdownRow> Breakdown(IReadOnlyList<FilterField> fields, JsonElement rows) =>
    [
        .. rows.EnumerateArray().Select(row => new BreakdownRow(
            new([.. fields.Select(field => names.For(field).ToOurs(row.GetProperty(api.Filters[field]).GetString() ?? ""))], null),
            Numbers(row, "views"))),
    ];

    public IReadOnlyList<SeriesBucket> Series(JsonElement answer, BucketUnit unit)
    {
        var views = Counts(answer.GetProperty("pageviews"), unit);
        var visitors = Counts(answer.GetProperty("sessions"), unit);
        return [.. views.Keys.Union(visitors.Keys).Select(label => new SeriesBucket(label, visitors.GetValueOrDefault(label), views.GetValueOrDefault(label)))];
    }

    public static HeadlineResult Headline(JsonElement numbers) => Numbers(numbers, "pageviews");

    private static HeadlineResult Numbers(JsonElement numbers, string views) => new(
        Number(numbers.GetProperty("visitors")),
        Number(numbers.GetProperty("visits")),
        Number(numbers.GetProperty(views)),
        Number(numbers.GetProperty("bounces")),
        Number(numbers.GetProperty("totaltime")));

    public static long Number(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? long.Parse(value.GetString()!, CultureInfo.InvariantCulture) : value.GetInt64();

    private object[] Saved(IReadOnlyList<ReportFilter> filters) =>
    [
        .. filters.Select(filter => new
        {
            name = api.Filters[filter.Field],
            @operator = api.Operators[filter.Operator],
            value = string.Join(',', filter.Values.Select(names.For(filter.Field).ToReference)),
        }),
    ];

    private KeyValuePair<string, string> Filter(ReportFilter filter, int index)
    {
        var map = names.For(filter.Field);
        return new(
            api.Filters[filter.Field] + (index == 0 ? "" : $"{index}"),
            $"{api.Operators[filter.Operator]}.{string.Join(',', filter.Values.Select(map.ToReference))}");
    }

    private Dictionary<string, long> Counts(JsonElement points, BucketUnit unit) => points.EnumerateArray().ToDictionary(
        point => labels.FromReference(point.GetProperty(ValueField).GetString()!, unit),
        static point => Number(point.GetProperty(CountField)));

    private static string Milliseconds(DateTimeOffset moment) => moment.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
}

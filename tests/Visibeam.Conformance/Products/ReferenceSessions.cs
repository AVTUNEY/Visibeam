using System.Globalization;
using System.Text.Json;
using Visibeam.Analytics.Lists;
using Visibeam.Analytics.Sessions;
using Visibeam.Analytics.Weekly;
using Visibeam.Conformance.Comparing;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceSessions(Func<string, CancellationToken, Task<JsonElement>> get, NameRules names)
{
    private const int MostRows = 500;

    public async Task<SessionAnswer> ReadAsync(string query, string? find, CancellationToken cancellationToken)
    {
        var search = find is null ? "" : $"&search={Uri.EscapeDataString(find)}";
        var totals = await get($"sessions/stats?{query}", cancellationToken);
        var page = await get($"sessions?{query}&pageSize={MostRows}{search}", cancellationToken);
        var rows = new List<SessionRecord>();
        foreach (var row in page.GetProperty("data").EnumerateArray())
        {
            rows.Add(await ReadAsync(row, cancellationToken));
        }

        return new(new(Total("visitors"), Total("visits"), Total("pageviews"), Total("events"), Total("countries")), Count(page, "count"), rows);

        long Total(string name) => Count(totals.GetProperty(name), "value");
    }

    public async Task<IReadOnlyList<WeeklyHour>> ReadWeeklyAsync(string query, CancellationToken cancellationToken)
    {
        var days = await get($"sessions/weekly?{query}", cancellationToken);
        return
        [
            .. days.EnumerateArray().SelectMany(static (day, weekday) => day.EnumerateArray()
                .Select((visitors, hour) => new WeeklyHour((DayOfWeek)weekday, hour, ReferenceReports.Number(visitors))))
                .Where(static hour => hour.Visitors > 0),
        ];
    }

    public static RealtimeAnswer Realtime(JsonElement answer)
    {
        var totals = answer.GetProperty("totals");
        return new(
            Count(totals, "views"),
            Count(totals, "visitors"),
            Count(totals, "events"),
            Count(totals, "countries"),
            answer.GetProperty("events").EnumerateArray().Count(static item => item.GetProperty("__type").GetString() != "session"),
            new Dictionary<ListKind, IReadOnlyList<ListRow>>
            {
                [ListKind.Pages] = Rows(answer, "urls"),
                [ListKind.Referrers] = Rows(answer, "referrers"),
                [ListKind.Countries] = Rows(answer, "countries"),
            });
    }

    private async Task<SessionRecord> ReadAsync(JsonElement row, CancellationToken cancellationToken)
    {
        var id = row.GetProperty("id").GetString();
        var profile = await get($"sessions/{id}", cancellationToken);
        var activity = await get($"sessions/{id}/activity?startAt={Milliseconds(profile, "firstAt")}&endAt={Milliseconds(profile, "lastAt")}", cancellationToken);
        var properties = await get($"sessions/{id}/properties", cancellationToken);
        return new()
        {
            Visits = Count(row, "visits"),
            Views = Count(row, "views"),
            Events = Count(row, "events"),
            First = row.GetProperty("firstAt").GetDateTimeOffset(),
            Last = row.GetProperty("lastAt").GetDateTimeOffset(),
            Seconds = Count(profile, "totaltime"),
            Activity = activity.GetArrayLength(),
            Identity = Text(profile, "distinctId"),
            Browser = Text(row, "browser") is { } browser ? names.For(ListKind.Browsers).ToOurs(browser) : null,
            Country = Text(row, "country"),
            Referrer = Text(profile, "referrerDomain"),
            Properties = properties.EnumerateArray().ToDictionary(static property => property.GetProperty("dataKey").GetString()!, Value),
        };
    }

    private static IReadOnlyList<ListRow> Rows(JsonElement answer, string name) =>
        [.. answer.GetProperty(name).EnumerateObject().Select(static row => new ListRow(row.Name, row.Value.GetInt64()))];

    private static long Count(JsonElement source, string name) => ReferenceReports.Number(source.GetProperty(name));

    private static string? Text(JsonElement source, string name) =>
        source.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text ? text : null;

    private static string Milliseconds(JsonElement source, string name) =>
        source.GetProperty(name).GetDateTimeOffset().ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);

    private static string Value(JsonElement property) => decimal.TryParse(
        Text(property, "numberValue"), NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
        ? number.ToString("0.####", CultureInfo.InvariantCulture)
        : Text(property, "stringValue") ?? "";
}

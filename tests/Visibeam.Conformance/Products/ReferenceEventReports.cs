using System.Globalization;
using System.Text.Json;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceEventReports(Func<string, Task<JsonElement>> get, string query, BucketUnit unit, BucketLabels labels)
{
    public const string CellDate = "yyyy-MM-dd HH:mm:ss";

    private const int MostRows = 100;

    private readonly EventFacts _facts = new();

    public async Task<EventFacts> ReadAsync(EventRequest request)
    {
        var filter = request.Event is { } name ? $"{query}&event=eq.{Uri.EscapeDataString(name)}" : query;
        var totals = (await get($"events/stats?{filter}")).GetProperty("data");
        _facts.Add("events.total", Number(totals, "events"));
        _facts.Add("events.visitors", Number(totals, "visitors"));
        _facts.Add("events.visits", Number(totals, "visits"));
        _facts.Add("events.names", Number(totals, "uniqueEvents"));
        var log = await get($"events?{filter}&pageSize={MostRows}");
        _facts.Add("log.total", Number(log, "count"));
        foreach (var (row, index) in log.GetProperty("data").EnumerateArray().Select(static (row, index) => (row, index)))
        {
            _facts.Add($"log[{index + 1}]", Text(row, "eventName") is { Length: > 0 } called ? called : Text(row, "urlPath"));
        }

        await (request.Event is { } chosen ? AddPropertiesAsync(chosen, filter, request.Properties) : AddNamesAsync());
        return _facts;
    }

    private async Task AddNamesAsync()
    {
        foreach (var row in (await get($"metrics?{query}&type=event")).EnumerateArray())
        {
            _facts.Add($"event[{Text(row, "x")}]", Number(row, "y"));
        }

        foreach (var row in (await get($"events/series?{query}")).EnumerateArray())
        {
            _facts.Add($"event[{Text(row, "x")}, {Label(row)}]", Number(row, "y"));
        }
    }

    private async Task AddPropertiesAsync(string name, string filter, IReadOnlyList<Analytics.Properties.PropertyKey> keys)
    {
        var totals = await get($"event-data/stats?{filter}");
        _facts.Add("properties.events", Number(totals, "events"));
        _facts.Add("properties.names", Number(totals, "properties"));
        _facts.Add("properties.values", Number(totals, "records"));
        var chosen = $"{query}&eventName={Uri.EscapeDataString(name)}";
        foreach (var row in (await get($"event-data/fields?{chosen}")).EnumerateArray())
        {
            _facts.Name(Text(row, "propertyName"), (PropertyKind)(short)Number(row, "dataType"), (long)Number(row, "total"));
        }

        foreach (var key in keys)
        {
            var property = $"{chosen}&propertyName={Uri.EscapeDataString(key.Name)}";
            await (key.Kind switch
            {
                PropertyKind.Number => AddNumbersAsync(key.Name, property),
                PropertyKind.Date => AddDatesAsync(key.Name, property),
                _ => AddValuesAsync(key, property),
            });
        }

        await AddRowsAsync(chosen);
    }

    private async Task AddNumbersAsync(string key, string property)
    {
        var numbers = await get($"event-data-pivot/numeric-stats?{property}");
        var first = numbers.ValueKind == JsonValueKind.Array ? numbers[0] : numbers;
        _facts.Add($"{key}.sum", Number(first, "total"));
        _facts.Add($"{key}.average", Number(first, "average"));
        _facts.Add($"{key}.median", Number(first, "median"));
        _facts.Add($"{key}.largest", Number(first, "max"));
        _facts.Add($"{key}.smallest", Number(first, "min"));
        foreach (var (metric, called) in new[] { ("sum", "sum"), ("avg", "average") })
        {
            foreach (var row in (await get($"event-data-pivot/numeric-series?{property}&metric={metric}")).EnumerateArray())
            {
                _facts.Add($"{key}.{called}[{Label(row)}]", Number(row, "y"));
            }
        }
    }

    private async Task AddDatesAsync(string key, string property)
    {
        var rows = (await get($"event-data-pivot/date-series?{property}")).EnumerateArray();
        foreach (var day in rows.GroupBy(static row => Text(row, "t")[..10]))
        {
            _facts.Value(key, day.Key, (long)day.Sum(static row => Number(row, "y")));
        }
    }

    private async Task AddValuesAsync(Analytics.Properties.PropertyKey key, string property)
    {
        foreach (var row in (await get($"event-data/values?{property}&dataType={(short)key.Kind}")).EnumerateArray())
        {
            _facts.Value(key.Name, Text(row, "value"), (long)Number(row, "total"));
            _facts.Values.TryGetValue($"{key.Name}.values", out var known);
            if (known is null)
            {
                _facts.Add($"{key.Name}.values", Number(row, "grandTotal"));
            }
        }

        var series = key.Kind == PropertyKind.List ? "array-series" : "property-series";
        foreach (var row in (await get($"event-data-pivot/{series}?{property}")).EnumerateArray())
        {
            _facts.Bucket(key.Name, Text(row, "x"), Label(row), (long)Number(row, "y"));
        }
    }

    private async Task AddRowsAsync(string chosen)
    {
        var table = await get($"event-data-pivot?{chosen}&pageSize={MostRows}");
        _facts.Add("rows.total", Number(table, "count"));
        foreach (var (row, index) in table.GetProperty("data").EnumerateArray().Select(static (row, index) => (row, index)))
        {
            var cells = row.GetProperty("propertyKeys").EnumerateArray().Zip(row.GetProperty("propertyValues").EnumerateArray());
            foreach (var (key, value) in cells)
            {
                _facts.Cell(index + 1, key.GetString()!, Cell(value.GetString() ?? ""));
            }
        }
    }

    private string Label(JsonElement row) => labels.FromReference(Text(row, "t"), unit);

    private static string Cell(string value) => value switch
    {
        _ when decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) => EventFacts.Text(number),
        _ when DateTime.TryParseExact(value, ["yyyy-MM-dd'T'HH:mm:ss'Z'", CellDate], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) =>
            date.ToString(CellDate, CultureInfo.InvariantCulture),
        _ => value,
    };

    private static string Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static decimal Number(JsonElement row, string name) => row.GetProperty(name) switch
    {
        { ValueKind: JsonValueKind.String } text => decimal.Parse(text.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture),
        { ValueKind: JsonValueKind.Number } number => number.GetDecimal(),
        _ => 0,
    };
}

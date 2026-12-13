using System.Globalization;
using System.Text.Json;
using Visibeam.Conformance.Comparing;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceVitals(Func<string, Task<JsonElement>> get, string query, BucketUnit unit, BucketLabels labels, NameRules names)
{
    private readonly EventFacts _facts = new();

    public async Task<EventFacts> ReadAsync()
    {
        var stats = await get($"performance/stats?{query}");
        _facts.Add("lcp.measured", (decimal)(Number(stats, "count") ?? 0));
        foreach (var vital in VitalFacts.Vitals)
        {
            var code = VitalFacts.Code(vital);
            Add(code, stats.GetProperty(code));
            foreach (var row in (await get($"performance/chart?{query}&metric={code}")).GetProperty("chart").EnumerateArray())
            {
                Add($"{code}[{labels.FromReference(row.GetProperty("t").GetString()!, unit)}]", row);
            }

            await AddListsAsync(vital);
        }

        return _facts;
    }

    private async Task AddListsAsync(WebVital vital)
    {
        var code = VitalFacts.Code(vital);
        foreach (var field in VitalFacts.Fields)
        {
            foreach (var row in (await get($"performance/metrics?{query}&metric={code}&type={VitalFacts.Code(field)}")).EnumerateArray())
            {
                var name = $"{code}.{VitalFacts.Code(field)}[{names.For(field).ToOurs(row.GetProperty("name").GetString() ?? "")}]";
                Add(name, row);
                _facts.Add($"{name}.measured", (decimal)(Number(row, "count") ?? 0));
            }
        }
    }

    private void Add(string name, JsonElement spread) => _facts.AddSpread(name, Number(spread, "p50"), Number(spread, "p75"), Number(spread, "p95"));

    private static double? Number(JsonElement row, string name) => row.GetProperty(name) switch
    {
        { ValueKind: JsonValueKind.String } text => double.Parse(text.GetString()!, CultureInfo.InvariantCulture),
        { ValueKind: JsonValueKind.Number } number => number.GetDouble(),
        _ => null,
    };
}

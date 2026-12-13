using System.Globalization;
using System.Text.Json;
using Visibeam.Analytics.Journeys;
using Visibeam.Conformance.Comparing;
using Visibeam.Conformance.Scenarios;
using Visibeam.Domain.Behaviour;
using Visibeam.Domain.Reporting;

namespace Visibeam.Conformance.Products;

internal sealed class ReferenceBehaviour(
    Func<string, Task<JsonElement>> get, Func<string, object, Task<string>> save, string query, BucketUnit unit, BucketLabels labels, ApiRules api, NameRules names)
{
    private readonly BehaviourFacts _facts = new();

    public async Task<BehaviourFacts> ReadAsync(BehaviourRequest request)
    {
        if (request.Goal is { } goal)
        {
            await AddGoalAsync(goal, request.By);
        }

        if (request.Funnel is { } funnel)
        {
            await AddFunnelAsync(funnel, request.By);
        }

        if (request.Journey is { } journey)
        {
            await AddJourneyAsync(journey);
        }

        if (request.WantsRetention)
        {
            foreach (var row in (await get($"retention?{query}")).EnumerateArray())
            {
                _facts.AddReturn(Day(row.GetProperty("date").GetString()!), (int)Number(row, "day"), Number(row, "visitors"), Number(row, "returnVisitors"));
            }
        }

        return _facts;
    }

    private async Task AddGoalAsync(ReportStep goal, FilterField? by)
    {
        var id = await save("goals", new { name = "Goal", parameters = new { type = Type(goal), value = goal.Value } });
        var stats = await get($"goals/{id}/stats?{query}");
        var summary = await get($"goals/{id}/summary?{query}");
        _facts.AddGoal(Number(stats, "total"), Number(stats, "num"), Number(summary, "completions"), Seconds(summary.GetProperty("median")));
        await AddSeriesAsync("goal", $"goals/{id}/chart?{query}");
        if (by is { } field)
        {
            foreach (var row in (await get($"goals/{id}/breakdown?{query}&field={api.Filters[field]}")).EnumerateArray())
            {
                _facts.Add($"goal.by[{Value(field, row)}]", $"{Number(row, "converted")} of {Number(row, "visitors")}");
            }
        }
    }

    private async Task AddFunnelAsync(SavedReportDefinition funnel, FilterField? by)
    {
        var steps = funnel.Steps.Select(step => new
        {
            type = Type(step),
            value = step.Value,
            filters = step.ToConditions().Select(static item => new { property = item.Key, @operator = Operator(item.Operator), value = item.Value }),
        });
        var id = await save("funnels", new { name = "Funnel", parameters = new { window = funnel.WindowMinutes, strict = funnel.IsStrict, steps } });
        var stats = (await get($"funnels/{id}/stats?{query}")).EnumerateArray().ToArray();
        var times = await get($"funnels/{id}/times?{query}");
        foreach (var (index, step) in stats.Index())
        {
            _facts.AddStep(index + 1, Number(step, "visitors"), Seconds(times.GetProperty("steps")[index]));
        }

        _facts.AddSeconds("funnel.median", Seconds(times.GetProperty("total")));
        await AddSeriesAsync("funnel", $"funnels/{id}/chart?{query}");
        if (by is { } field)
        {
            foreach (var row in (await get($"funnels/{id}/breakdown?{query}&field={api.Filters[field]}")).EnumerateArray())
            {
                _facts.Add($"funnel.by[{Value(field, row)}]", string.Join(' ', row.GetProperty("visitors").EnumerateArray().Select(static item => item.GetInt64())));
            }
        }
    }

    private async Task AddJourneyAsync(JourneyRequest journey)
    {
        var limits = new[] { ("startStep", journey.Start), ("endStep", journey.End) }
            .Where(static limit => limit.Item2 is not null).Select(static limit => $"&{limit.Item1}={Uri.EscapeDataString(limit.Item2!.Name)}");
        foreach (var row in (await get($"journeys?{query}&steps={journey.Steps}{string.Concat(limits)}")).EnumerateArray())
        {
            var steps = row.GetProperty("items").EnumerateArray().Where(static item => item.ValueKind == JsonValueKind.String).Select(static item => item.GetString()!);
            _facts.AddPath(steps, Number(row, "count"));
        }
    }

    private async Task AddSeriesAsync(string report, string path)
    {
        foreach (var row in (await get(path)).EnumerateArray())
        {
            _facts.AddBucket(report, labels.FromReference(row.GetProperty("t").GetString()!, unit), Number(row, "entered"), Number(row, "converted"));
        }
    }

    private string Value(FilterField field, JsonElement row) => names.For(field).ToOurs(row.GetProperty("name").GetString() ?? "");

    private static string Type(ReportStep step) => step.Kind == CohortActionKind.Event ? "event" : "path";

    private static string Operator(PropertyOperator propertyOperator) => propertyOperator switch
    {
        PropertyOperator.Is => "eq",
        PropertyOperator.IsNot => "neq",
        PropertyOperator.Contains => "c",
        _ => "dnc",
    };

    private static DateOnly Day(string text) => DateOnly.ParseExact(text[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static long Number(JsonElement row, string name) => ReferenceReports.Number(row.GetProperty(name));

    private static long? Seconds(JsonElement value) => value.ValueKind == JsonValueKind.Null ? null : ReferenceReports.Number(value);
}

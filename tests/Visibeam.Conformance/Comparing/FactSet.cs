using System.Globalization;
using Visibeam.Analytics.Breakdown;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Lists;
using Visibeam.Conformance.Products;
using Visibeam.Conformance.Scenarios;

namespace Visibeam.Conformance.Comparing;

public sealed class FactSet
{
    private const string Instant = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
    private const string None = "none";

    private static readonly Dictionary<string, string> _nothing = [];

    private readonly Dictionary<string, string> _facts = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string> Values => _facts;

    public void Add(int position, Delivery delivery)
    {
        if (delivery != Delivery.Accepted)
        {
            _facts.Add($"event[{position}]", $"{delivery}");
        }
    }

    public void Add(string report, ReportAnswer answer)
    {
        AddNumbers($"{report}/headline", answer.Headline);
        AddNumbers($"{report}/comparison", answer.Comparison);
        foreach (var bucket in answer.Series)
        {
            AddCount($"{report}/series.views[{bucket.Label}]", bucket.Views);
            AddCount($"{report}/series.visitors[{bucket.Label}]", bucket.Visitors);
        }

        foreach (var (kind, rows) in answer.Lists)
        {
            AddRows($"{report}/{ListNames.Of(kind)}", rows);
        }

        foreach (var (kind, rows) in answer.FullLists)
        {
            AddNumbers($"{report}/full.{ListNames.Of(kind)}", rows);
        }

        AddNumbers($"{report}/breakdown", answer.Breakdown);
        AddSite(report, answer);
        foreach (var (name, value) in (answer.Events?.Values ?? _nothing).Concat(answer.Growth?.Values ?? _nothing).Concat(answer.Vitals?.Values ?? _nothing)
            .Concat(answer.Recording?.Values ?? _nothing))
        {
            _facts.Add($"{report}/{name}", value);
        }

        foreach (var (name, value) in answer.Behaviour?.Values ?? new Dictionary<string, string>())
        {
            _facts.Add($"{report}/{name}", value);
        }

        foreach (var (name, value) in SessionFacts.Of(answer))
        {
            _facts.Add($"{report}/{name}", value);
        }
    }

    private void AddSite(string report, ReportAnswer answer)
    {
        if (answer.Trend is { } trend)
        {
            _facts.Add($"{report}/trend.visitors", Text(trend.Visitors));
            _facts.Add($"{report}/trend.halves", string.Join(' ', trend.HalfDays));
        }

        if (answer.Activity is { } activity)
        {
            _facts.Add($"{report}/activity.first", Text(activity.FirstEventAt));
            _facts.Add($"{report}/activity.last", Text(activity.LastEventAt));
            _facts.Add($"{report}/activity.active", Text(activity.ActiveVisitors));
        }
    }

    private void AddRows(string list, IReadOnlyList<ListRow> rows)
    {
        foreach (var row in rows)
        {
            _facts.Add($"{list}[{(row.Country is null ? row.Value : $"{row.Value}, {row.Country}")}]", Text(row.Visitors));
        }
    }

    private void AddNumbers(string table, IReadOnlyList<BreakdownRow> rows)
    {
        foreach (var row in rows)
        {
            AddNumbers($"{table}[{string.Join(", ", row.Key.Country is { } country ? [.. row.Key.Values, country] : row.Key.Values)}]", row.Numbers);
        }
    }

    private void AddNumbers(string name, HeadlineResult? numbers)
    {
        if (numbers is null)
        {
            return;
        }

        _facts.Add($"{name}.views", Text(numbers.Views));
        _facts.Add($"{name}.visitors", Text(numbers.Visitors));
        _facts.Add($"{name}.visits", Text(numbers.Visits));
        _facts.Add($"{name}.bounces", Text(numbers.Bounces));
        _facts.Add($"{name}.seconds", Text(numbers.TotalSeconds));
    }

    private void AddCount(string name, long count)
    {
        if (count != 0)
        {
            _facts.Add(name, Text(count));
        }
    }

    private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);

    private static string Text(DateTimeOffset? moment) => moment?.UtcDateTime.ToString(Instant, CultureInfo.InvariantCulture) ?? None;
}

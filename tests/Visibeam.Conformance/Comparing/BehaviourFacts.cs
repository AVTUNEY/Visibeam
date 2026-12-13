using System.Globalization;

namespace Visibeam.Conformance.Comparing;

public sealed class BehaviourFacts
{
    private const string None = "none";

    private readonly SortedDictionary<string, string> _facts = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string> Values => _facts;

    public void Add(string name, string value) => _facts.Add(name, value);

    public void AddGoal(long visitors, long converted, long completions, long? median)
    {
        Add("goal.visitors", Text(visitors));
        Add("goal.converted", Text(converted));
        Add("goal.completions", Text(completions));
        AddSeconds("goal.median", median);
    }

    public void AddStep(int step, long visitors, long? median)
    {
        Add($"funnel.step{step}", Text(visitors));
        if (step > 1)
        {
            AddSeconds($"funnel.step{step}.median", median);
        }
    }

    public void AddSeconds(string name, long? seconds) => Add(name, seconds is { } known ? Text(known) : None);

    public void AddBucket(string report, string label, long entered, long converted)
    {
        if (entered > 0)
        {
            Add($"{report}.over[{label}]", $"{converted} of {entered}");
        }
    }

    public void AddPath(IEnumerable<string> steps, long visits)
    {
        var name = $"journey[{string.Join(" > ", steps)}]";
        _facts[name] = _facts.TryGetValue(name, out var before) ? $"{before} + {visits}" : Text(visits);
    }

    public void AddReturn(DateOnly day, int later, long visitors, long returned) =>
        Add($"retention[{day:yyyy-MM-dd} +{later}]", $"{returned} of {visitors}");

    private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);
}

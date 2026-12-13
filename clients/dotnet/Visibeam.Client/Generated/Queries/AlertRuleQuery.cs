namespace Visibeam.Client;

public sealed record AlertRuleQuery : IQuery
{
    public string? Metric { get; init; }

    public string? Event { get; init; }

    public string? Test { get; init; }

    public double? Threshold { get; init; }

    public string? Period { get; init; }

    public string? Zone { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("metric", Metric);
        query.Add("event", Event);
        query.Add("test", Test);
        query.Add("threshold", Threshold);
        query.Add("period", Period);
        query.Add("zone", Zone);
    }
}

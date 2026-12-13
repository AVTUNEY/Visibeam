namespace Visibeam.Client;

public sealed record AttributionQuery : IQuery
{
    public string? Range { get; init; }

    public string? Compare { get; init; }

    public string? Zone { get; init; }

    public IReadOnlyList<string>? Filters { get; init; }

    public IReadOnlyList<string>? PropertyFilters { get; init; }

    public string? Match { get; init; }

    public string? Bounces { get; init; }

    public Guid? Segment { get; init; }

    public Guid? Cohort { get; init; }

    public string? Goal { get; init; }

    public string? GoalValue { get; init; }

    public string? Model { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("range", Range);
        query.Add("compare", Compare);
        query.Add("zone", Zone);
        query.Add("f", Filters);
        query.Add("p", PropertyFilters);
        query.Add("match", Match);
        query.Add("bounces", Bounces);
        query.Add("segment", Segment);
        query.Add("cohort", Cohort);
        query.Add("goal", Goal);
        query.Add("is", GoalValue);
        query.Add("model", Model);
    }
}

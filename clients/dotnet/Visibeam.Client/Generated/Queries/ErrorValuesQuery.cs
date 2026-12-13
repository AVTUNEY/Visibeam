namespace Visibeam.Client;

public sealed record ErrorValuesQuery : IQuery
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

    public string? By { get; init; }

    public int? Limit { get; init; }

    public Guid? Issue { get; init; }

    public string? Status { get; init; }

    public string? Release { get; init; }

    public string? Environment { get; init; }

    public string? Search { get; init; }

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
        query.Add("by", By);
        query.Add("limit", Limit);
        query.Add("issue", Issue);
        query.Add("status", Status);
        query.Add("release", Release);
        query.Add("environment", Environment);
        query.Add("q", Search);
    }
}

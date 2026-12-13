namespace Visibeam.Client;

public sealed record BuyersQuery : IQuery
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

    public string? Currency { get; init; }

    public string? Event { get; init; }

    public string? Search { get; init; }

    public string? Sort { get; init; }

    public string? Order { get; init; }

    public int? Page { get; init; }

    public int? Limit { get; init; }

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
        query.Add("currency", Currency);
        query.Add("event", Event);
        query.Add("q", Search);
        query.Add("sort", Sort);
        query.Add("order", Order);
        query.Add("page", Page);
        query.Add("limit", Limit);
    }
}

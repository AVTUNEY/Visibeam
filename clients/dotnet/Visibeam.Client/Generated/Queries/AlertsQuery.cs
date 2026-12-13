namespace Visibeam.Client;

public sealed record AlertsQuery : IQuery
{
    public int? Days { get; init; }

    public int? Limit { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("days", Days);
        query.Add("limit", Limit);
    }
}

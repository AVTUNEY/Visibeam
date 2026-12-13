namespace Visibeam.Client;

public sealed record SessionEventsQuery : IQuery
{
    public int? Page { get; init; }

    public int? Limit { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("page", Page);
        query.Add("limit", Limit);
    }
}

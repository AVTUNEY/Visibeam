namespace Visibeam.Client;

public sealed record DeliveriesQuery : IQuery
{
    public int? Limit { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("limit", Limit);
    }
}

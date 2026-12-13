namespace Visibeam.Client;

public sealed record SiteVisitorsQuery : IQuery
{
    public string? Zone { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("zone", Zone);
    }
}

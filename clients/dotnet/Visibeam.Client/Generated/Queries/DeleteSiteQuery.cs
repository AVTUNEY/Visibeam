namespace Visibeam.Client;

public sealed record DeleteSiteQuery : IQuery
{
    public required string Name { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("name", Name);
    }
}

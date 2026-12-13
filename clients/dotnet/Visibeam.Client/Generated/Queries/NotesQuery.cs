namespace Visibeam.Client;

public sealed record NotesQuery : IQuery
{
    public string? Range { get; init; }

    public string? Zone { get; init; }

    void IQuery.Write(QueryText query)
    {
        query.Add("range", Range);
        query.Add("zone", Zone);
    }
}

namespace Visibeam.Storage.Visitors;

internal sealed record VisitorTable(string Name, bool HasSession)
{
    public string Owned => HasSession
        ? "site_id = $1 and session_id = any($2)"
        : "site_id = $1 and visit_id in (select visits.id from visits where visits.site_id = $1 and visits.session_id = any($2))";
}

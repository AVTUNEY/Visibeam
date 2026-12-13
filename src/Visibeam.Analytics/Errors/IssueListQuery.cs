using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Errors;

public static class IssueListQuery
{
    public static async Task<IssueList> RunAsync(
        TenantSession session, ReportScope scope, ErrorFilter filter, IssueOrder order, bool isAscending, PageRequest page, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            with found as (
                select events.issue_id, count(*) as occurrences, count(distinct events.visit_id) as visits
                from {ErrorSql.Source}
                where {ErrorSql.Matching(sql, filter)}
                group by 1),
            shown as (
                select {IssueSql.Columns}, found.occurrences, found.visits
                from found join error_issues as issue on issue.site_id = {sql.Site} and issue.id = found.issue_id
                order by {Column(order)} {(isAscending ? "asc" : "desc")}, issue.id
                limit {sql.Add(page.Size)} offset {sql.Add(page.Skip)})
            select shown.*, (select count(*) from found) from shown
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<IssueRow>();
        var total = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(IssueSql.Read(reader), reader.GetInt64(IssueSql.Width), reader.GetInt64(IssueSql.Width + 1)));
            total = reader.GetInt64(IssueSql.Width + 2);
        }

        return new(rows, total);
    }

    private static string Column(IssueOrder order) => order switch
    {
        IssueOrder.LastSeen => "issue.last_seen_at",
        IssueOrder.FirstSeen => "issue.first_seen_at",
        IssueOrder.Occurrences => "found.occurrences",
        IssueOrder.Visits => "found.visits",
        _ => throw new ArgumentOutOfRangeException(nameof(order), order, "Issues are not sorted by this."),
    };
}

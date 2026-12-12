using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Headline;

public static class HeadlineQuery
{
    public static async Task<HeadlineResult> RunAsync(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select {HeadlineSql.Totals(scope.Filters)}
            from (
                select events.session_id, events.visit_id,
                    {HeadlineSql.OfVisit}
                from events
                where {sql.Matching}
                group by events.session_id, events.visit_id
            ) as visit
            where {HeadlineSql.VisitCounts}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return HeadlineSql.Read(reader, 0);
    }
}

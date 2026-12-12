using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Sessions;

public static class SessionTotalsQuery
{
    public static async Task<SessionTotals> RunAsync(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select
                count(distinct events.session_id),
                count(distinct events.visit_id),
                count(*) filter (where events.kind <> {ReportSql.CustomEvent}),
                count(*) filter (where events.kind = {ReportSql.CustomEvent}),
                count(distinct events.country) filter (where events.country <> '')
            from events
            where {sql.Matching}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3), reader.GetInt64(4));
    }
}

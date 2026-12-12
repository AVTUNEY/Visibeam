using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Events;

public static class EventTotalsQuery
{
    public static async Task<EventTotals> RunAsync(TenantSession session, ReportScope scope, string? name, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select count(*), count(distinct events.session_id), count(distinct events.visit_id), count(distinct events.name)
            from events
            where {sql.Matching} and {EventSql.Custom(name, sql)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3));
    }
}

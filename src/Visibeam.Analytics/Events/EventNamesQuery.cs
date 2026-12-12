using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Events;

public static class EventNamesQuery
{
    public static async Task<IReadOnlyList<EventName>> RunAsync(
        TenantSession session, ReportScope scope, int limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select events.name, count(*), count(distinct events.session_id)
            from events
            where {sql.Matching} and {EventSql.Custom(null, sql)}
            group by 1
            order by 2 desc, 1
            limit {sql.Add(limit)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var names = new List<EventName>();
        while (await reader.ReadAsync(cancellationToken))
        {
            names.Add(new(reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2)));
        }

        return names;
    }
}

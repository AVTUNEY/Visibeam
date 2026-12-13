using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Errors;

public static class OccurrenceListQuery
{
    public static async Task<OccurrenceList> RunAsync(
        TenantSession session, ReportScope scope, ErrorFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select events.id, events.occurred_at, events.session_id, events.path, events.browser, events.operating_system,
                events.release, events.environment, count(*) over ()
            from {ErrorSql.Source}
            where {ErrorSql.Matching(sql, filter)}
            order by events.occurred_at desc, events.id
            limit {sql.Add(page.Size)} offset {sql.Add(page.Skip)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<OccurrenceRow>();
        var total = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(
                reader.GetGuid(0), reader.GetFieldValue<DateTimeOffset>(1), reader.GetGuid(2), reader.GetString(3),
                Text(reader, 4), Text(reader, 5), Text(reader, 6), Text(reader, 7)));
            total = reader.GetInt64(8);
        }

        return new(rows, total);
    }

    private static string? Text(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);
}

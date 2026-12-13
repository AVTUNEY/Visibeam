using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class PropertyTableQuery
{
    public static async Task<PropertyTable> RunAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, PageRequest page, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var total = await CountAsync(session, scope, subject, cancellationToken);
        return new(total == 0 ? [] : await RowsAsync(session, scope, subject, page.Within(total), cancellationToken), total);
    }

    private static async Task<long> CountAsync(TenantSession session, ReportScope scope, PropertySubject subject, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(session, $"select count(distinct property.holder) from {PropertySource.For(subject, sql)}");
        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task<IReadOnlyList<PropertyTableRow>> RowsAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, PageRequest page, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var source = PropertySource.For(subject, sql);
        await using var command = sql.Command(
            session,
            $"""
            with page as (
                select property.holder as id, property.at as moment
                from {source}
                group by 1, 2
                order by 2 desc, 1 desc
                limit {sql.Add(page.Size)} offset {sql.Add(page.Skip)})
            select property.holder, property.session_id, property.at, property.name, property.path,
                property.key, property.kind, property.text_value, property.number_value, property.date_value
            from {source}
            join page on page.id = property.holder and page.moment = property.at
            order by property.at desc, property.holder desc, property.key, property.kind
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<PropertyTableRow>();
        var properties = new List<EventProperty>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetGuid(0);
            if (rows.Count == 0 || rows[^1].Id != id)
            {
                properties = [];
                rows.Add(new(id, reader.GetGuid(1), reader.GetFieldValue<DateTimeOffset>(2), Text(reader, 3), Text(reader, 4), properties));
            }

            properties.Add(Property(reader));
        }

        return rows;
    }

    private static EventProperty Property(NpgsqlDataReader reader) => new(
        reader.GetString(5),
        (PropertyKind)reader.GetInt16(6),
        Text(reader, 7),
        reader.IsDBNull(8) ? null : reader.GetDecimal(8),
        reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9));

    private static string? Text(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);
}

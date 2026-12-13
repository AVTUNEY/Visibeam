using System.Runtime.CompilerServices;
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

    public static async IAsyncEnumerable<PropertyTableRow> StreamAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, subject, page: null);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await foreach (var row in ReadAsync(reader, cancellationToken))
        {
            yield return row;
        }
    }

    private static async Task<IReadOnlyList<PropertyTableRow>> RowsAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, PageRequest page, CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, subject, page);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<PropertyTableRow>();
        await foreach (var row in ReadAsync(reader, cancellationToken))
        {
            rows.Add(row);
        }

        return rows;
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, PropertySubject subject, PageRequest? page)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        var source = PropertySource.For(subject, sql);
        var (paged, join) = page is not { } shown ? ("", "") : (
            $"""
            with page as (
                select property.holder as id, property.at as moment
                from {source}
                group by 1, 2
                order by 2 desc, 1 desc
                limit {sql.Add(shown.Size)} offset {sql.Add(shown.Skip)})
            """,
            "join page on page.id = property.holder and page.moment = property.at");
        return sql.Command(
            session,
            $"""
            {paged}
            select property.holder, property.session_id, property.at, property.name, property.path,
                property.key, property.kind, property.text_value, property.number_value, property.date_value
            from {source}
            {join}
            order by property.at desc, property.holder desc, property.key, property.kind
            """);
    }

    private static async IAsyncEnumerable<PropertyTableRow> ReadAsync(
        NpgsqlDataReader reader, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        PropertyTableRow? row = null;
        var properties = new List<EventProperty>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetGuid(0);
            if (row?.Id != id)
            {
                if (row is not null)
                {
                    yield return row;
                }

                properties = [];
                row = new(id, reader.GetGuid(1), reader.GetFieldValue<DateTimeOffset>(2), Text(reader, 3), Text(reader, 4), properties);
            }

            properties.Add(Property(reader));
        }

        if (row is not null)
        {
            yield return row;
        }
    }

    private static EventProperty Property(NpgsqlDataReader reader) => new(
        reader.GetString(5),
        (PropertyKind)reader.GetInt16(6),
        Text(reader, 7),
        reader.IsDBNull(8) ? null : reader.GetDecimal(8),
        reader.IsDBNull(9) ? null : reader.GetFieldValue<DateTimeOffset>(9));

    private static string? Text(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetString(column);
}

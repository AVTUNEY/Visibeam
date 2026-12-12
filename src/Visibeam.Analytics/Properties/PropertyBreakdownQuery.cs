using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class PropertyBreakdownQuery
{
    public static async Task<PropertyBreakdown> RunAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, PropertyKey key, int limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var value = ValueSql.For(key.Kind, sql);
        await using var command = sql.Command(
            session,
            $"""
            select {value.Expression} as value, count(*), (sum(count(*)) over ())::bigint, count(*) over ()
            from {PropertySource.For(subject, sql)}{value.Join}
            where {PropertySource.Only(key, sql)}
            group by 1
            order by 2 desc, 1
            limit {sql.Add(limit)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<PropertyValueRow>();
        var (total, distinct) = (0L, 0L);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(reader.GetString(0), reader.GetInt64(1)));
            (total, distinct) = (reader.GetInt64(2), reader.GetInt64(3));
        }

        return new(rows, total, distinct);
    }
}

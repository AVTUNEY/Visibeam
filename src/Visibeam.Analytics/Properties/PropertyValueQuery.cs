using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class PropertyValueQuery
{
    public static async Task<IReadOnlyList<string>> RunAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, PropertyKey key, string typed, int limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var value = ValueSql.For(key.Kind, sql);
        await using var command = sql.Command(
            session,
            $"""
            select {value.Expression} as value
            from {PropertySource.For(subject, sql)}{value.Join}
            where {PropertySource.Only(key, sql)} and {value.Expression} <> '' and {value.Expression} ilike any({sql.Add(TextSql.Patterns([typed.Trim()]))})
            group by 1
            order by count(*) desc, 1
            limit {sql.Add(limit)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var values = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }
}

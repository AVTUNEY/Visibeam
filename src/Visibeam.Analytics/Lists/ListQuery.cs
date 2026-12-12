using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Lists;

public static class ListQuery
{
    public static async Task<IReadOnlyList<ListRow>> RunAsync(
        TenantSession session, ReportScope scope, ListKind kind, int limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var field = ListFields.Of(kind);
        var dimension = DimensionSql.For(field, sql, 0);
        var country = field is FilterField.Region or FilterField.City ? "events.country" : "null::text";
        await using var command = sql.Command(
            session,
            $"""
            select {dimension.Value}, count(distinct events.session_id), {country}
            from events {dimension.Join}
            where {sql.Matching} and events.kind <> {ReportSql.CustomEvent} and {dimension.Value} <> ''
            group by 1, 3
            order by 2 desc, 1, 3
            limit {sql.Add(limit)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<ListRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(reader.GetString(0), reader.GetInt64(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
        }

        return rows;
    }
}

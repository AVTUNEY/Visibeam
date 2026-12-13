using Visibeam.Analytics.Querying;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class HeatPagesQuery
{
    public static async Task<HeatPageList> RunAsync(
        TenantSession session, ReportScope scope, InteractionKind kind, string? search, PageRequest page, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var heat = HeatSql.For(scope);
        var sql = heat.Sql;
        var typed = string.IsNullOrEmpty(search) ? "" : $" and page_interactions.path ilike any({sql.Add(TextSql.Patterns([search]))})";
        await using var command = sql.Command(
            session,
            $"""
            with found as (
                select page_interactions.path, count(*) as interactions, count(distinct page_interactions.visit_id) as visits
                from page_interactions
                where {heat.Matching(kind)}{typed}
                group by page_interactions.path)
            select (select count(*) from found), path, interactions, visits from found
            order by visits desc, interactions desc, path
            offset {sql.Add(page.Skip)} limit {sql.Add(page.Size)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<HeatPage>();
        var total = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            total = reader.GetInt64(0);
            rows.Add(new(reader.GetString(1), reader.GetInt64(2), reader.GetInt64(3)));
        }

        return new(rows, total);
    }
}

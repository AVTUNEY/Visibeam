using Visibeam.Analytics.Querying;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class HeatWidthsQuery
{
    public static async Task<IReadOnlyList<WidthCount>> RunAsync(
        TenantSession session, ReportScope scope, InteractionKind kind, string path, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var heat = HeatSql.For(scope);
        var sql = heat.Sql;
        await using var command = sql.Command(
            session,
            $"""
            select page_interactions.width_class, count(distinct page_interactions.visit_id)
            from page_interactions
            where {heat.Matching(kind)} and page_interactions.path = {sql.Add(path)}
            group by page_interactions.width_class
            order by 2 desc, 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var widths = new List<WidthCount>();
        while (await reader.ReadAsync(cancellationToken))
        {
            widths.Add(new((WidthClass)reader.GetInt16(0), reader.GetInt64(1)));
        }

        return widths;
    }
}

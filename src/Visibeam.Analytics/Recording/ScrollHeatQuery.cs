using Visibeam.Analytics.Querying;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class ScrollHeatQuery
{
    private const int StepSize = 10;
    private const int Deepest = 100;

    public static async Task<ScrollHeat> RunAsync(
        TenantSession session, ReportScope scope, string path, WidthClass width, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var heat = HeatSql.For(scope);
        var sql = heat.Sql;
        await using var command = sql.Command(
            session,
            $"""
            with seen as (
                select page_interactions.visit_id, max(page_interactions.depth) as depth
                from page_interactions
                where {heat.OnPage(InteractionKind.Scroll, path, width)}
                group by page_interactions.visit_id)
            select steps.depth, (select count(*) from seen where seen.depth >= steps.depth),
                (select count(*) from seen), (select percentile_cont(0.5) within group (order by seen.depth) from seen)
            from generate_series({StepSize}, {Deepest}, {StepSize}) as steps (depth)
            order by steps.depth
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var steps = new List<ScrollStep>();
        var (visits, typical) = (0L, default(double?));
        while (await reader.ReadAsync(cancellationToken))
        {
            steps.Add(new(reader.GetInt32(0), reader.GetInt64(1)));
            (visits, typical) = (reader.GetInt64(2), reader.IsDBNull(3) ? null : reader.GetDouble(3));
        }

        return new(visits, typical, steps);
    }
}

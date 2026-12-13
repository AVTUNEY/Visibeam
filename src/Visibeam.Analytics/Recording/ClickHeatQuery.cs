using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class ClickHeatQuery
{
    private const int MostSpots = 5_000;
    private const int MostElements = 25;

    public static async Task<ClickHeat> RunAsync(
        TenantSession session, ReportScope scope, string path, WidthClass width, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var (count, visits) = await TotalsAsync(
            Command(static clicks => $"select count(*), count(distinct page_interactions.visit_id) from page_interactions where {clicks}"), cancellationToken);
        var spots = await RowsAsync(
            Command(static clicks =>
                $"""
                select least(page_interactions.x * {ClickHeat.Columns}::bigint / page_interactions.page_width, {ClickHeat.Columns - 1})::integer,
                    least(page_interactions.y * {ClickHeat.Rows}::bigint / page_interactions.page_height, {ClickHeat.Rows - 1})::integer, count(*)
                from page_interactions where {clicks}
                group by 1, 2 order by 3 desc, 1, 2 limit {MostSpots}
                """),
            static reader => new HeatSpot(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt64(2)),
            cancellationToken);
        var elements = await RowsAsync(
            Command(static clicks =>
                $"""
                select coalesce(page_interactions.element, ''), count(*), count(distinct page_interactions.visit_id)
                from page_interactions where {clicks}
                group by 1 order by 2 desc, 3 desc, 1 limit {MostElements}
                """),
            static reader => new ClickedElement(reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2)),
            cancellationToken);
        return new(count, visits, spots, elements);

        NpgsqlCommand Command(Func<string, string> text)
        {
            var heat = HeatSql.For(scope);
            return heat.Sql.Command(session, text(heat.OnPage(InteractionKind.Click, path, width)));
        }
    }

    private static async Task<(long Clicks, long Visits)> TotalsAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        var totals = await RowsAsync(command, static reader => (reader.GetInt64(0), reader.GetInt64(1)), cancellationToken);
        return totals[0];
    }

    private static async Task<IReadOnlyList<T>> RowsAsync<T>(NpgsqlCommand command, Func<NpgsqlDataReader, T> read, CancellationToken cancellationToken)
    {
        await using (command)
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<T>();
            while (await reader.ReadAsync(cancellationToken))
            {
                rows.Add(read(reader));
            }

            return rows;
        }
    }
}

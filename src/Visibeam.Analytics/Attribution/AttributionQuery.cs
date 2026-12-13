using System.Runtime.CompilerServices;
using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Attribution;

public static class AttributionQuery
{
    public static async Task<AttributionResult> RunAsync(
        TenantSession session, ReportScope scope, Conversion conversion, AttributionModel model, int limit, CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, conversion, model, limit);
        return await ReadAsync(command, cancellationToken);
    }

    public static async IAsyncEnumerable<AttributionRow> StreamAsync(
        TenantSession session, ReportScope scope, Conversion conversion, AttributionModel model, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, conversion, model, limit: null);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!reader.IsDBNull(4))
            {
                yield return Row(reader);
            }
        }
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, Conversion conversion, AttributionModel model, int? limit)
    {
        var sql = ReportSql.For(scope);
        var direction = model == AttributionModel.First ? "asc" : "desc";
        return sql.Command(
            session,
            $"""
            with conversions as materialized (
                select events.session_id, events.visit_id, events.occurred_at
                from events
                where {sql.Matching} and {AttributionSql.Converts(conversion, sql)}),
            converted as (select session_id, max(occurred_at) as last_at from conversions group by session_id),
            clicks as materialized (
                select distinct on (events.session_id) events.*
                from events
                join converted on converted.session_id = events.session_id and events.occurred_at <= converted.last_at
                where {sql.InRange} and {AttributionSql.NamesASource}
                order by events.session_id, events.occurred_at {direction}, events.id {direction}),
            counted as (
                select sources.kind, sources.value, count(*) as visitors
                from clicks cross join lateral (values {AttributionSql.Sources}) as sources (kind, value)
                where sources.value <> ''
                group by 1, 2),
            ranked as (
                select counted.*, row_number() over (partition by kind order by visitors desc, value) as position
                from counted)
            select totals.conversions, totals.visitors, totals.visits, (select count(*) from clicks), ranked.kind, ranked.value, ranked.visitors
            from (
                select count(*) as conversions, count(distinct session_id) as visitors, count(distinct visit_id) as visits from conversions
            ) as totals
            left join ranked on {(limit is { } most ? $"ranked.position <= {sql.Add(most)}" : "true")}
            order by ranked.kind, ranked.position
            """);
    }

    private static async Task<AttributionResult> ReadAsync(NpgsqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<AttributionRow>();
        AttributionResult? result = null;
        while (await reader.ReadAsync(cancellationToken))
        {
            result ??= new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3), rows);
            if (!reader.IsDBNull(4))
            {
                rows.Add(Row(reader));
            }
        }

        return result!;
    }

    private static AttributionRow Row(NpgsqlDataReader reader) => new((AttributionSource)reader.GetInt16(4), reader.GetString(5), reader.GetInt64(6));
}

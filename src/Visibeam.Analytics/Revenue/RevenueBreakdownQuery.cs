using System.Runtime.CompilerServices;
using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Revenue;

public static class RevenueBreakdownQuery
{
    public static IReadOnlyList<FilterField> Fields { get; } =
    [
        FilterField.Referrer, FilterField.ReferrerBrand, FilterField.Channel, FilterField.EntryPage, FilterField.CampaignSource,
        FilterField.CampaignMedium, FilterField.CampaignName, FilterField.CampaignContent, FilterField.CampaignTerm, FilterField.Country, FilterField.Region,
        FilterField.City, FilterField.Language, FilterField.Device, FilterField.Browser, FilterField.OperatingSystem,
    ];

    public static async Task<IReadOnlyList<RevenueRow>> RunAsync(
        TenantSession session, ReportScope scope, RevenueRequest request, FilterField field, int limit, CancellationToken cancellationToken)
    {
        var rows = new List<RevenueRow>();
        await foreach (var row in StreamAsync(session, scope, request, field, limit, cancellationToken))
        {
            rows.Add(row);
        }

        return rows;
    }

    public static async IAsyncEnumerable<RevenueRow> StreamAsync(
        TenantSession session, ReportScope scope, RevenueRequest request, FilterField field, int? limit, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, request, field, limit);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            yield return new(
                reader.GetString(0),
                reader.GetString(1) is { Length: > 0 } code ? code : null,
                reader.GetDecimal(2),
                reader.GetInt64(3),
                reader.GetInt64(4));
        }
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, RevenueRequest request, FilterField field, int? limit)
    {
        var sql = ReportSql.For(scope);
        var revenue = new RevenueSql(sql, scope);
        var dimension = Dimension(field, sql);
        var country = field is FilterField.Region or FilterField.City ? "coalesce(arrivals.country, '')" : "''";
        return sql.Command(
            session,
            $"""
            with {revenue.Visitors},
            sales as ({revenue.Sales(request)}),
            buyers as (select session_id, sum(amount) as total, count(*) as orders from sales group by session_id),
            arrivals as (
                select distinct on (events.session_id) events.*
                from events
                where {sql.InRange} and events.session_id in (select session_id from buyers)
                order by events.session_id, {Preference(sql, scope)}events.occurred_at, events.id)
            select {dimension.Value}, {country}, sum(buyers.total), sum(buyers.orders)::bigint, count(*)
            from buyers
            join arrivals on arrivals.session_id = buyers.session_id {dimension.Join}
            group by 1, 2
            order by 3 desc, 1, 2
            {(limit is { } most ? $"limit {sql.Add(most)}" : "")}
            """);
    }

    private static DimensionSql Dimension(FilterField field, ReportSql sql) => field switch
    {
        _ when !Fields.Contains(field) => throw new ArgumentOutOfRangeException(nameof(field), field, "Revenue has no such list."),
        FilterField.Channel or FilterField.EntryPage => new(
            "coalesce(visit.value, '')",
            $"""
            left join ({VisitSql.Values(field, $"{sql.InsideRange} and inside.visit_id in (select visit_id from arrivals)")}) as visit
                on visit.visit_id = arrivals.visit_id
            """),
        _ => new($"coalesce({FieldSql.Expression(field, "arrivals")}, '')"),
    };

    private static string Preference(ReportSql sql, ReportScope scope)
    {
        var sources = RevenueSourceFilters.Of(scope.Filters);
        return sources.IsEmpty ? "" : $"(case when true{sql.Beside(scope with { Filters = sources }).Filters} then 0 else 1 end), ";
    }
}

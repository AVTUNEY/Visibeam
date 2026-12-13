using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Revenue;

public static class RevenueEventsQuery
{
    public static async Task<IReadOnlyList<RevenueEvent>> RunAsync(
        TenantSession session, ReportScope scope, string currency, int? limit, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var revenue = new RevenueSql(sql, scope);
        await using var command = sql.Command(
            session,
            $"""
            with {revenue.Visitors},
            sales as ({revenue.Sales(new(currency))})
            select coalesce(event_name, ''), sum(amount), count(*)
            from sales
            group by 1
            order by 2 desc, 1
            {(limit is { } most ? $"limit {sql.Add(most)}" : "")}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var events = new List<RevenueEvent>();
        while (await reader.ReadAsync(cancellationToken))
        {
            events.Add(new(reader.GetString(0), reader.GetDecimal(1), reader.GetInt64(2)));
        }

        return events;
    }
}

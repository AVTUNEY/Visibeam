using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Revenue;

public static class RevenueTotalsQuery
{
    public static async Task<RevenueTotals> RunAsync(
        TenantSession session, ReportScope scope, RevenueRequest request, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var revenue = new RevenueSql(sql, scope);
        await using var command = sql.Command(
            session,
            $"""
            with {revenue.Visitors},
            sales as ({revenue.Sales(request)})
            select coalesce(sum(amount), 0), count(*), count(distinct session_id), (select count(*) from matching)
            from sales
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(reader.GetDecimal(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3));
    }
}

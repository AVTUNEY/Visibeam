using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Revenue;

public static class RevenueCurrenciesQuery
{
    public static async Task<IReadOnlyList<RevenueCurrency>> RunAsync(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        var revenue = new RevenueSql(sql, scope);
        await using var command = sql.Command(
            session,
            $"""
            with {revenue.Visitors},
            sales as ({revenue.SalesOfAnyCurrency})
            select currency, count(*) from sales group by currency order by 2 desc, 1
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var currencies = new List<RevenueCurrency>();
        while (await reader.ReadAsync(cancellationToken))
        {
            currencies.Add(new(reader.GetString(0), reader.GetInt64(1)));
        }

        return currencies;
    }
}

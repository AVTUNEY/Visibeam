using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class PropertyTotalsQuery
{
    public static async Task<PropertyTotals> RunAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"select count(distinct property.holder), count(distinct property.key), count(*) from {PropertySource.For(subject, sql)}");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2));
    }
}

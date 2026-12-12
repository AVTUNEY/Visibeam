using Visibeam.Analytics.Querying;
using Visibeam.Domain.Events;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Properties;

public static class PropertyNamesQuery
{
    private const int MostNames = 500;

    public static async Task<IReadOnlyList<PropertyName>> RunAsync(
        TenantSession session, ReportScope scope, PropertySubject subject, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select property.key, property.kind, count(*)
            from {PropertySource.For(subject, sql)}
            group by 1, 2
            order by 3 desc, 1, 2
            limit {sql.Add(MostNames)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var names = new List<PropertyName>();
        while (await reader.ReadAsync(cancellationToken))
        {
            names.Add(new(reader.GetString(0), (PropertyKind)reader.GetInt16(1), reader.GetInt64(2)));
        }

        return names;
    }
}

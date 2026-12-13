using Visibeam.Analytics.Querying;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Vitals;

public static class VitalsListQuery
{
    public static IReadOnlyList<FilterField> Fields { get; } =
    [
        FilterField.Path, FilterField.Title, FilterField.Device, FilterField.Browser, FilterField.OperatingSystem, FilterField.Screen,
        FilterField.Country, FilterField.Region, FilterField.City, FilterField.Language, FilterField.Hostname, FilterField.Tag,
    ];

    public static async Task<IReadOnlyList<VitalRow>> RunAsync(
        TenantSession session, ReportScope scope, WebVital vital, FilterField field, VitalOrder order, int limit, CancellationToken cancellationToken)
    {
        if (!Fields.Contains(field))
        {
            throw new ArgumentOutOfRangeException(nameof(field), field, "Vitals are not listed by this field.");
        }

        var sql = ReportSql.For(scope);
        var value = $"coalesce({FieldSql.Expression(field)}, '')";
        var country = field is FilterField.Region or FilterField.City ? "events.country" : "null::text";
        await using var command = sql.Command(
            session,
            $"""
            select * from (
                select {value}, {VitalSql.Spread(vital)}, {country}
                from {VitalSql.Source}
                where {sql.Matching} and {VitalSql.Column(vital)} is not null
                group by 1, 6) as listed (value, median, typical, slowest, total, country)
            order by {(order == VitalOrder.Slowest ? "typical desc, total desc" : "total desc, typical desc")}, value, country
            limit {sql.Add(limit)}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<VitalRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new(reader.GetString(0), VitalSql.Read(reader, 1), reader.IsDBNull(5) ? null : reader.GetString(5)));
        }

        return rows;
    }
}

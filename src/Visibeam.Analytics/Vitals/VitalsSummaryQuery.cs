using Visibeam.Analytics.Querying;
using Visibeam.Domain.Monitoring;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Vitals;

public static class VitalsSummaryQuery
{
    private const int Width = VitalSql.SpreadWidth + 3;

    private static readonly WebVital[] _vitals = Enum.GetValues<WebVital>();

    public static async Task<IReadOnlyList<VitalSummary>> RunAsync(TenantSession session, ReportScope scope, CancellationToken cancellationToken)
    {
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session, $"select {string.Join(",\n", _vitals.Select(vital => Columns(vital, sql)))} from {VitalSql.Source} where {sql.Matching}");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return
        [
            .. _vitals.Select((vital, index) =>
            {
                var first = index * Width;
                var grades = first + VitalSql.SpreadWidth;
                return new VitalSummary(vital, VitalSql.Read(reader, first), reader.GetInt64(grades), reader.GetInt64(grades + 1), reader.GetInt64(grades + 2));
            }),
        ];
    }

    private static string Columns(WebVital vital, ReportSql sql)
    {
        var column = VitalSql.Column(vital);
        var threshold = VitalThreshold.Of(vital);
        var good = sql.Add(threshold.Good);
        var poor = sql.Add(threshold.Poor);
        return $"""
            {VitalSql.Spread(vital)},
                count(*) filter (where {column} <= {good}),
                count(*) filter (where {column} > {good} and {column} <= {poor}),
                count(*) filter (where {column} > {poor})
            """;
    }
}

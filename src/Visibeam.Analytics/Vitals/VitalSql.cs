using Npgsql;
using Visibeam.Domain.Monitoring;

namespace Visibeam.Analytics.Vitals;

internal static class VitalSql
{
    public const string Source = "vitals as events";
    public const int SpreadWidth = 4;

    public static string Column(WebVital vital) => vital switch
    {
        WebVital.Lcp => "events.lcp",
        WebVital.Inp => "events.inp",
        WebVital.Cls => "events.cls",
        WebVital.Fcp => "events.fcp",
        WebVital.Ttfb => "events.ttfb",
        _ => throw new ArgumentOutOfRangeException(nameof(vital), vital, "The vital has no column."),
    };

    public static string Spread(WebVital vital)
    {
        var column = Column(vital);
        return $"""
            percentile_cont(0.5) within group (order by {column}),
                percentile_cont(0.75) within group (order by {column}),
                percentile_cont(0.95) within group (order by {column}),
                count({column})
            """;
    }

    public static VitalSpread Read(NpgsqlDataReader reader, int first) =>
        new(Number(reader, first), Number(reader, first + 1), Number(reader, first + 2), reader.IsDBNull(first + 3) ? 0 : reader.GetInt64(first + 3));

    private static double? Number(NpgsqlDataReader reader, int column) => reader.IsDBNull(column) ? null : reader.GetDouble(column);
}

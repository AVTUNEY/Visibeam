using System.Runtime.CompilerServices;
using Npgsql;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Changes;

public static class ChangeQuery
{
    private const string BeforePrefix = "before_";
    private const int NumbersPerPeriod = 5;

    private static readonly string[] _numbers = HeadlineSql.Columns.Split(", ");
    private static readonly string _columns = $"{HeadlineSql.Columns}, {string.Join(", ", _numbers.Select(static name => BeforePrefix + name))}";
    private static readonly string _bothPeriods = string.Join(
        ", ",
        [
            .. _numbers.Select(static name => $"coalesce(later.{name}, 0) as {name}"),
            .. _numbers.Select(static name => $"coalesce(earlier.{name}, 0) as {BeforePrefix}{name}"),
        ]);

    public static async Task<ChangeResult> RunAsync(
        TenantSession session, ReportScope scope, DateRange before, ChangeRequest request, CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, before, request, out var table);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<ChangeRow>();
        var size = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            size = reader.GetInt64(0);
            if (!reader.IsDBNull(1))
            {
                rows.Add(Row(reader, table));
            }
        }

        return new(rows, size);
    }

    public static async IAsyncEnumerable<ChangeRow> StreamAsync(
        TenantSession session, ReportScope scope, DateRange before, ChangeRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, before, request, out var table);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!reader.IsDBNull(1))
            {
                yield return Row(reader, table);
            }
        }
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, DateRange before, ChangeRequest request, out ValueTableSql table)
    {
        var sql = ReportSql.For(scope);
        table = new(sql, request.Values);
        var counted =
            $"""
            with later as ({table.Numbers(sql, scope.Filters)}),
            earlier as ({table.Numbers(sql.Beside(scope with { Range = before }), scope.Filters)}),
            counted as materialized (select {table.Keys}, {_bothPeriods} from later full join earlier using ({table.Keys}))
            """;
        var metric = request.Metric == HeadlineMetric.Views ? "views" : "visitors";
        return sql.Command(
            session,
            table.Page(counted, _columns, $"{Order(request, metric)} {(request.IsAscending ? "asc" : "desc")}, {metric} desc, {BeforePrefix}{metric} desc"));
    }

    private static ChangeRow Row(NpgsqlDataReader reader, ValueTableSql table) => new(
        table.Read(reader), HeadlineSql.Read(reader, table.FirstNumber), HeadlineSql.Read(reader, table.FirstNumber + NumbersPerPeriod));

    private static string Order(ChangeRequest request, string metric) => request.Column switch
    {
        ChangeColumn.Now => metric,
        ChangeColumn.Before => BeforePrefix + metric,
        ChangeColumn.Change => $"{metric} - {BeforePrefix}{metric}",
        ChangeColumn.Value => "lower(label0)",
        _ => throw new ArgumentOutOfRangeException(nameof(request), request.Column, "The column has no order."),
    };
}

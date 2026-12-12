using System.Runtime.CompilerServices;
using Npgsql;
using Visibeam.Analytics.Headline;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Values;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Breakdown;

public static class BreakdownQuery
{
    public static async Task<BreakdownResult> RunAsync(
        TenantSession session, ReportScope scope, BreakdownRequest request, CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, request, out var table);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<BreakdownRow>();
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

    public static async IAsyncEnumerable<BreakdownRow> StreamAsync(
        TenantSession session, ReportScope scope, BreakdownRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, request, out var table);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!reader.IsDBNull(1))
            {
                yield return Row(reader, table);
            }
        }
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, BreakdownRequest request, out ValueTableSql table)
    {
        var sql = ReportSql.For(scope);
        table = new(sql, request.Values);
        var counted = $"with counted as materialized ({table.Numbers(sql, scope.Filters)})";
        return sql.Command(session, table.Page(counted, HeadlineSql.Columns, $"{Order(request)} {(request.IsAscending ? "asc" : "desc")}, visitors desc"));
    }

    private static BreakdownRow Row(NpgsqlDataReader reader, ValueTableSql table) => new(table.Read(reader), HeadlineSql.Read(reader, table.FirstNumber));

    private static string Order(BreakdownRequest request) => request.Column switch
    {
        BreakdownColumn.Visitors => "visitors",
        BreakdownColumn.Visits => "visits",
        BreakdownColumn.Views => "views",
        BreakdownColumn.BounceRate => "bounces::double precision / visits",
        BreakdownColumn.VisitDuration => "seconds::double precision / visits",
        BreakdownColumn.Value => $"lower(label{request.Field})",
        _ => throw new ArgumentOutOfRangeException(nameof(request), request.Column, "The column has no order."),
    };
}

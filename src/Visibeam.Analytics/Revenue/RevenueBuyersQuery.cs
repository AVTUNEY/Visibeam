using System.Runtime.CompilerServices;
using Npgsql;
using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Revenue;

public static class RevenueBuyersQuery
{
    private const int VisitorColumn = 5;

    public static async Task<RevenueBuyers> RunAsync(
        TenantSession session, ReportScope scope, RevenueBuyersRequest request, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        await using var command = Command(session, scope, request, request.Page);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<RevenueBuyer>();
        var size = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            size = reader.GetInt64(0);
            if (!reader.IsDBNull(1))
            {
                rows.Add(Row(reader));
            }
        }

        return new(rows, size);
    }

    public static async IAsyncEnumerable<RevenueBuyer> StreamAsync(
        TenantSession session, ReportScope scope, RevenueBuyersRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var command = Command(session, scope, request, page: null);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            if (!reader.IsDBNull(1))
            {
                yield return Row(reader);
            }
        }
    }

    private static NpgsqlCommand Command(TenantSession session, ReportScope scope, RevenueBuyersRequest request, PageRequest? page)
    {
        session.RefuseShares();
        var sql = ReportSql.For(scope);
        var revenue = new RevenueSql(sql, scope);
        var order = $"{Column(request.Order)} {(request.IsAscending ? "asc" : "desc")}, last_at desc, session_id";
        var part = page is { } shown ? $"offset {sql.Add(shown.Skip)} limit {sql.Add(shown.Size)}" : "";
        return sql.Command(
            session,
            $"""
            with {revenue.Visitors},
            sales as ({revenue.Sales(request.Revenue)}),
            buyers as (
                select session_id, sum(amount) as total, count(*) as orders, max(occurred_at) as last_at
                from sales
                where {(request.Search is { } search ? SessionSearchSql.Condition("sales.session_id", sql, search) : "true")}
                group by session_id)
            select counted.size, page.session_id, page.total, page.orders, page.last_at, {VisitorSql.Columns("sessions")}
            from (select count(*) as size from buyers) as counted
            left join (
                select * from buyers order by {order} {part}
            ) as page on true
            left join sessions on sessions.site_id = {sql.Site} and sessions.id = page.session_id
            order by {order}
            """);
    }

    private static RevenueBuyer Row(NpgsqlDataReader reader) => new(
        reader.GetGuid(1), VisitorSql.Read(reader, VisitorColumn), reader.GetDecimal(2), reader.GetInt64(3), reader.GetFieldValue<DateTimeOffset>(4));

    private static string Column(RevenueOrder order) => order switch
    {
        RevenueOrder.LastOrder => "last_at",
        RevenueOrder.Sum => "total",
        RevenueOrder.Orders => "orders",
        _ => throw new ArgumentOutOfRangeException(nameof(order), order, "The table has no such order."),
    };
}

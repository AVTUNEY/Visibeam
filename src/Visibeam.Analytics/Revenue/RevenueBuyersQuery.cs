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
        var sql = ReportSql.For(scope);
        var revenue = new RevenueSql(sql, scope);
        var order = $"{Column(request.Order)} {(request.IsAscending ? "asc" : "desc")}, last_at desc, session_id";
        await using var command = sql.Command(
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
                select * from buyers order by {order} offset {sql.Add(request.Page.Skip)} limit {sql.Add(request.Page.Size)}
            ) as page on true
            left join sessions on sessions.site_id = {sql.Site} and sessions.id = page.session_id
            order by {order}
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<RevenueBuyer>();
        var size = 0L;
        while (await reader.ReadAsync(cancellationToken))
        {
            size = reader.GetInt64(0);
            if (!reader.IsDBNull(1))
            {
                rows.Add(new(
                    reader.GetGuid(1), VisitorSql.Read(reader, VisitorColumn), reader.GetDecimal(2), reader.GetInt64(3), reader.GetFieldValue<DateTimeOffset>(4)));
            }
        }

        return new(rows, size);
    }

    private static string Column(RevenueOrder order) => order switch
    {
        RevenueOrder.LastOrder => "last_at",
        RevenueOrder.Sum => "total",
        RevenueOrder.Orders => "orders",
        _ => throw new ArgumentOutOfRangeException(nameof(order), order, "The table has no such order."),
    };
}

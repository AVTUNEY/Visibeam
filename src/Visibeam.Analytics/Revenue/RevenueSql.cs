using Visibeam.Analytics.Querying;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Revenue;

internal sealed class RevenueSql(ReportSql sql, ReportScope scope)
{
    public string Visitors => $"matching as (select distinct events.session_id from events where {sql.Matching})";

    public string Sales(RevenueRequest request) =>
        $"{SalesOfAnyCurrency} and revenue.currency = {sql.Add(request.Currency)}{(request.Event is { } name ? $" and revenue.event_name = {sql.Add(name)}" : "")}";

    public string SalesOfAnyCurrency =>
        $"""
        select revenue.session_id, revenue.occurred_at, revenue.event_name, revenue.currency, revenue.amount
        from revenue
        where revenue.site_id = {sql.Site} and revenue.occurred_at >= {sql.From} and revenue.occurred_at < {sql.Until}{OfMatchingVisitors}
        """;

    private string OfMatchingVisitors => scope.Filters.IsEmpty ? "" : " and revenue.session_id in (select session_id from matching)";
}

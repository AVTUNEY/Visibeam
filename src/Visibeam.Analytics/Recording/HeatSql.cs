using Visibeam.Analytics.Querying;
using Visibeam.Domain.Recording;
using Visibeam.Domain.Reporting;

namespace Visibeam.Analytics.Recording;

internal sealed class HeatSql
{
    private readonly string _pages;

    private HeatSql(ReportScope scope, IEnumerable<ReportFilter> pages)
    {
        Sql = ReportSql.For(scope);
        _pages = string.Concat(pages.Select(filter => $" and {TextSql.Condition("page_interactions.path", filter.Operator, filter.Values, Sql)}"));
    }

    public ReportSql Sql { get; }

    public static HeatSql For(ReportScope scope)
    {
        var fields = scope.Filters.Fields;
        return scope.Filters.MatchAny
            ? new(scope, [])
            : new(
                scope with { Filters = scope.Filters with { Fields = [.. fields.Where(static filter => filter.Field != FilterField.Path)] } },
                fields.Where(static filter => filter.Field == FilterField.Path));
    }

    public string Matching(InteractionKind kind) =>
        $"""
        page_interactions.site_id = {Sql.Site} and page_interactions.kind = {(int)kind}
                and page_interactions.occurred_at >= {Sql.From} and page_interactions.occurred_at < {Sql.Until}{_pages}{RecordingSql.Matching(Sql, "page_interactions")}
        """;

    public string OnPage(InteractionKind kind, string path, WidthClass width) =>
        $"{Matching(kind)} and page_interactions.path = {Sql.Add(path)} and page_interactions.width_class = {(int)width}";
}

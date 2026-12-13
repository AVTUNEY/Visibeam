using Visibeam.Analytics.Querying;
using Visibeam.Domain.Recording;

namespace Visibeam.Analytics.Recording;

internal static class HeatSql
{
    public static string Matching(ReportSql sql, InteractionKind kind) =>
        $"""
        page_interactions.site_id = {sql.Site} and page_interactions.kind = {(int)kind}
                and page_interactions.occurred_at >= {sql.From} and page_interactions.occurred_at < {sql.Until}{RecordingSql.Matching(sql, "page_interactions")}
        """;

    public static string OnPage(ReportSql sql, InteractionKind kind, string path, WidthClass width) =>
        $"{Matching(sql, kind)} and page_interactions.path = {sql.Add(path)} and page_interactions.width_class = {(int)width}";
}

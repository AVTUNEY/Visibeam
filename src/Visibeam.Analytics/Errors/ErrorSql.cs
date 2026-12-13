using Visibeam.Analytics.Querying;

namespace Visibeam.Analytics.Errors;

internal static class ErrorSql
{
    public const string Source =
        "error_occurrences as events join error_issues as issue on issue.site_id = events.site_id and issue.id = events.issue_id";

    public static string Matching(ReportSql sql, ErrorFilter filter)
    {
        var conditions = new List<string> { sql.Matching };
        if (filter.Issue is { } issue)
        {
            conditions.Add($"events.issue_id = {sql.Add(issue)}");
        }

        if (filter.Status is { } status)
        {
            conditions.Add($"issue.status = {sql.Add((short)status)}");
        }

        if (filter.Release is { } release)
        {
            conditions.Add($"events.release = {sql.Add(release)}");
        }

        if (filter.Environment is { } environment)
        {
            conditions.Add($"events.environment = {sql.Add(environment)}");
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            conditions.Add($"(events.name || ': ' || events.message) ilike any({sql.Add(TextSql.Patterns([filter.Search.Trim()]))})");
        }

        return string.Join(" and ", conditions);
    }
}

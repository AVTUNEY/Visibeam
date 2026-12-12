using Visibeam.Analytics.Querying;

namespace Visibeam.Analytics.Sessions;

internal static class SessionSearchSql
{
    private const int ShortestId = 8;

    public static string Condition(string session, ReportSql sql, SessionSearch search)
    {
        var typed = sql.Add(TextSql.Patterns([search.Text]));
        return $"""
            {session} in (
                select sessions.id from sessions
                where sessions.site_id = {sql.Site} and sessions.last_seen_at >= {sql.From} and sessions.first_seen_at < {sql.Until} and (
                    sessions.distinct_id ilike any({typed}) or sessions.city ilike any({typed})
                    or sessions.browser ilike any({typed}) or sessions.operating_system ilike any({typed}) or sessions.device ilike any({typed})
                    or sessions.device = any({sql.Add(search.Devices.ToArray())}) or sessions.country = any({sql.Add(search.Countries.ToArray())}){ById(sql, search.Text)}))
            """;
    }

    private static string ById(ReportSql sql, string text) =>
        text.Length >= ShortestId && text.All(static character => char.IsAsciiHexDigit(character) || character == '-')
            ? $" or starts_with(sessions.id::text, {sql.Add(text.ToLowerInvariant())})"
            : "";
}

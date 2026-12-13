using Visibeam.Analytics.Querying;
using Visibeam.Analytics.Sessions;
using Visibeam.Domain.Reporting;
using Visibeam.Storage.Tenancy;

namespace Visibeam.Analytics.Recording;

public static class RecordingListQuery
{
    public static async Task<RecordingList> RunAsync(
        TenantSession session, ReportScope scope, RecordingSearch search, PageRequest page, CancellationToken cancellationToken)
    {
        session.RefuseShares();
        var counting = ReportSql.For(scope);
        await using var total = counting.Command(session, $"select count(*) {Found(counting, search)}");
        var count = (long)(await total.ExecuteScalarAsync(cancellationToken))!;
        if (count == 0)
        {
            return new([], 0);
        }

        var within = page.Within(count);
        var sql = ReportSql.For(scope);
        await using var command = sql.Command(
            session,
            $"""
            select {RecordingSql.Columns}
            from (
                select recordings.* {Found(sql, search)}
                order by recordings.started_at desc, recordings.visit_id
                offset {sql.Add(within.Skip)} limit {sql.Add(within.Size)}
            ) as recordings
            {RecordingSql.Joins}
            order by recordings.started_at desc, recordings.visit_id
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<RecordingRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(RecordingSql.Read(reader));
        }

        return new(rows, count);
    }

    private static string Found(ReportSql sql, RecordingSearch search) =>
        $"""
        from recordings
            where recordings.site_id = {sql.Site} and recordings.started_at >= {sql.From} and recordings.started_at < {sql.Until}
                and recordings.ended_at - recordings.started_at >= make_interval(secs => {sql.Add((double)search.LeastSeconds)})
                {(search.IsSaved ? "and recordings.saved_at is not null" : "")}{RecordingSql.Matching(sql, "recordings")}{Typed(sql, search)}
        """;

    private static string Typed(ReportSql sql, RecordingSearch search)
    {
        if (search is not { Visitor: { } visitor, Text: { } text })
        {
            return "";
        }

        var typed = sql.Add(TextSql.Patterns([text]));
        return $"""
             and (recordings.name ilike any({typed}) or {SessionSearchSql.Condition("recordings.session_id", sql, visitor)}
                or recordings.visit_id in (select events.visit_id from events where {sql.InRange} and events.path ilike any({typed})))
            """;
    }
}
